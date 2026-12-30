using System.Collections.Concurrent;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Core.HotReload;

using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Shader.Loader;
using TKingEngine.Modules.Shader.Source;

namespace TKingEngine.Modules.Shader.HotReload
{
    /// <summary>
    ///     Coordinates shader-specific processing of generic resource changes.
    /// </summary>
    /// <remarks>
    ///     Generic filesystem observation and stabilization remain in
    ///     <c>TKE.Core.HotReload</c>. This coordinator owns only shader filtering,
    ///     shader reload, and the existing graphics invalidation bridge.
    /// </remarks>
    internal sealed class ShaderHotReloadCoordinator : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private static readonly HashSet<string> ShaderExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".vert", ".frag", ".comp", ".geom", ".tesc", ".tese" };

        private static readonly LogCategory LogCategory = LogCategory.Module;
        private static readonly string      LogContext = nameof(ShaderHotReloadCoordinator);

        private readonly ILogger                                                                            _logger;
        private readonly IAssetLoader                                                                       _assetLoader;
        private readonly IShaderLoader                                                                      _shaderLoader;
        private readonly IGraphicsPipelineInvalidationSink                                                  _graphicsManager;
        private readonly CancellationToken                                                                  _shutdownToken;
        private readonly TimeSpan?                                                                          _debounceWindow;
        private readonly Func<string, bool>?                                                                _isAccessible;
        private readonly ShaderDependencyIndex?                                                             _dependencyIndex;
        private readonly ShaderReloadGenerationStore                                                        _generations;
        private          IEngineWorkerPool?                                                                 _workerPool;
        private          Func<Action, bool>?                                                                _postGameAction;
        private readonly ConcurrentDictionary<string, IEngineWorkerJob>                                     _workerJobs = new(StringComparer.OrdinalIgnoreCase);
        private          ShaderRuntimeStateStore?                                                           _runtimeState;
        private          Func<string, ShaderStage, ShaderArtifactId>?                                       _resolveArtifactId;
        private          Func<string, ShaderArtifactId, ShaderArtifactId, long, ShaderRecompositionResult>? _recompose;
        private          Action<ShaderRecompositionResult>?                                                 _publishRecomposition;

        private readonly List<(ResourceWatcher Watcher, ResourceChangeStabilizer Stabilizer, string Root)> _watchers = new();
        private          bool                                                                              _disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderHotReloadCoordinator(
            ILogger                           logger,
            IAssetLoader                      assetLoader,
            IShaderLoader                     shaderLoader,
            IGraphicsPipelineInvalidationSink graphicsManager,
            CancellationToken                 shutdownToken,
            ShaderDependencyIndex?            dependencyIndex = null,
            ShaderReloadGenerationStore?      generations = null
            ) : this(
            logger,
            assetLoader,
            shaderLoader,
            graphicsManager,
            shutdownToken,
            debounceWindow: null,
            isAccessible:   null,
            dependencyIndex,
            generations
            )
        {
        }

        internal ShaderHotReloadCoordinator(
            ILogger                           logger,
            IAssetLoader                      assetLoader,
            IShaderLoader                     shaderLoader,
            IGraphicsPipelineInvalidationSink graphicsManager,
            CancellationToken                 shutdownToken,
            TimeSpan?                         debounceWindow,
            Func<string, bool>?               isAccessible,
            ShaderDependencyIndex?            dependencyIndex = null,
            ShaderReloadGenerationStore?      generations     = null
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(assetLoader);
            ArgumentNullException.ThrowIfNull(shaderLoader);
            ArgumentNullException.ThrowIfNull(graphicsManager);

            _logger          = logger;
            _assetLoader     = assetLoader;
            _shaderLoader    = shaderLoader;
            _graphicsManager = graphicsManager;
            _shutdownToken   = shutdownToken;
            _debounceWindow  = debounceWindow;
            _isAccessible    = isAccessible;
            _dependencyIndex = dependencyIndex;
            _generations     = generations ?? new ShaderReloadGenerationStore();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WATCH AND ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        public void Watch(string assetsRoot)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetsRoot);
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_workerPool is null || _postGameAction is null)
                throw new InvalidOperationException(
                    "Shader hot reload requires the engine worker runtime before watching assets."
                    );

            string root = Path.GetFullPath(assetsRoot);
            if (!Directory.Exists(root))
                return;

            var stabilizer = new ResourceChangeStabilizer(
                root,
                change => OnStabilized(root, change),
                debounceWindow: _debounceWindow,
                isAccessible: _isAccessible,
                failed: ex => _logger.Error(
                    LogCategory,
                    LogContext,
                    $"Stabilizer failure for '{root}'.",
                    ex
                    )
                );

            var watcher = new ResourceWatcher(
                root,
                "*.*",
                stabilizer.Observe,
                ex => _logger.Error(
                    LogCategory,
                    LogContext,
                    $"Watcher error for '{root}'.",
                    ex
                    )
                );

            _watchers.Add((watcher, stabilizer, root));
            watcher.Start();
            _logger.Info(
                LogCategory,
                LogContext,
                $"Shader hot-reload watching: '{root}'."
                );
        }

        public void AttachWorkerRuntime(IEngineWorkerPool workerPool, Func<Action, bool> postGameAction)
        {
            ArgumentNullException.ThrowIfNull(workerPool);
            ArgumentNullException.ThrowIfNull(postGameAction);
            if (_workerPool is not null || _postGameAction is not null)
                throw new InvalidOperationException(
                    "Shader worker integration is already attached."
                    );

            _workerPool = workerPool;
            _postGameAction = postGameAction;
        }

        public void AttachRuntimeState(
            ShaderRuntimeStateStore                                                            runtimeState,
            Func<string, ShaderStage, ShaderArtifactId>                                        resolveArtifactId,
            Func<string, ShaderArtifactId, ShaderArtifactId, long, ShaderRecompositionResult>? recompose = null,
            Action<ShaderRecompositionResult>?                                                 publishRecomposition = null
            )
        {
            ArgumentNullException.ThrowIfNull(runtimeState);
            ArgumentNullException.ThrowIfNull(resolveArtifactId);
            _runtimeState = runtimeState;
            _resolveArtifactId = resolveArtifactId;
            _recompose = recompose;
            _publishRecomposition = publishRecomposition;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void StopAll()
        {
            foreach (var (watcher, _, _) in _watchers)
                watcher.Stop();

            foreach (IEngineWorkerJob job in _workerJobs.Values)
                job.Cancel();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            foreach (var (watcher, stabilizer, _) in _watchers)
            {
                watcher.Dispose();
                stabilizer.Dispose();
            }

            _watchers.Clear();

            foreach (IEngineWorkerJob job in _workerJobs.Values)
                job.Cancel();
            foreach (IEngineWorkerJob job in _workerJobs.Values)
                job.WaitForCompletion();
            _workerJobs.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnStabilized(string assetsRoot, StableResourceChange change)
        {
            if (_shutdownToken.IsCancellationRequested)
                return;

            string physicalPath = Path.GetFullPath(Path.Combine(assetsRoot, change.Path));
            _assetLoader.TryGetLogicalPath(physicalPath, out string? rawLogicalKey);
            // ═══ Deleted and renamed files are commonly removed from the reverse path
            // ═══ cache before the watcher event is stabilized. Keep the logical event
            // ═══ identity in that case; a missing file must not silently erase LKG state.
            rawLogicalKey ??= change.Path.Replace(Path.DirectorySeparatorChar, '/');

            string shaderKey = NormalizeToSourceKey(rawLogicalKey);
            string ext = Path.GetExtension(shaderKey.Replace(Path.DirectorySeparatorChar, '/')).ToLowerInvariant();
            if (!ShaderExtensions.Contains(ext))
                return;

            if (change.ChangeType == ResourceChangeType.Deleted)
            {
                _logger.Error(LogCategory, LogContext,
                    $"Shader source was deleted: '{shaderKey}'. The last known-good version remains active."
                );

                return;
            }

            var affectedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string affectedRoot in _dependencyIndex?.FindAffectedRoots(shaderKey)
                         ?? new[] { shaderKey })
                affectedSet.Add(affectedRoot);

            // ═══ A rename has two identities: dependants still point at the old
            // ═══ include/root while the new identity is what the compiler resolves.
            // ═══ Reprocess both sides, but never remove the old runtime object here.
            if (change.ChangeType == ResourceChangeType.Renamed && !string.IsNullOrWhiteSpace(change.PreviousPath))
            {
                string previousPhysicalPath = Path.GetFullPath(Path.Combine(assetsRoot, change.PreviousPath));
                _assetLoader.TryGetLogicalPath(previousPhysicalPath, out string? previousLogicalKey);
                previousLogicalKey ??= change.PreviousPath.Replace(Path.DirectorySeparatorChar, '/');
                string previousShaderKey = NormalizeToSourceKey(previousLogicalKey);
                foreach (string affectedRoot in _dependencyIndex?.FindAffectedRoots(previousShaderKey)
                             ?? new[] { previousShaderKey })
                    affectedSet.Add(affectedRoot);
            }

            if (affectedSet.Count == 0)
                affectedSet.Add(shaderKey);

            foreach (string root in affectedSet)
            {
                _logger.Info(LogCategory, LogContext,
                    $"Shader change detected: '{shaderKey}', affected root '{root}' — scheduling generation."
                );

                ShaderReloadLease lease = _generations.Begin(root);
                if (!_postGameAction!(() => SubmitReload(root, lease)))
                    lease.Dispose();
            }
        }

        private void SubmitReload(string shaderKey, ShaderReloadLease lease)
        {
            if (_shutdownToken.IsCancellationRequested || !lease.IsCurrent)
            {
                lease.Dispose();

                return;
            }

            IEngineWorkerJob? job = _workerPool!.Submit(
                token =>
                {
                    _shaderLoader.Reload(shaderKey, token,
                        () => lease.IsCurrent && !_shutdownToken.IsCancellationRequested
                    );

                    return true;
                },
                unchecked((ulong)lease.Generation),
                lease.CancellationToken,
                result =>
                {
                    try
                    {
                        _workerJobs.TryRemove(shaderKey, out _);
                        if (result.IsCompleted && lease.IsCurrent)
                        {
                            if (PublishRuntimeArtifact(shaderKey, lease))
                                _graphicsManager.RequestPipelineInvalidation(DeriveVertexPath(shaderKey));
                        }

                        else if (result.IsFailed)
                                _logger.Error(LogCategory, LogContext,
                                $"Worker shader reload FAILED for '{shaderKey}'.",
                                result.Error ?? new InvalidOperationException(
                                    "Worker shader reload failed without an exception."
                                    )
                                );
                    }

                    finally
                    {
                        lease.Dispose();
                    }
                }
                );

            if (job is null)
                lease.Dispose();
            else
                _workerJobs[shaderKey] = job;
        }

        private bool PublishRuntimeArtifact(string shaderKey, ShaderReloadLease lease)
        {
            if (_runtimeState is null || _resolveArtifactId is null)
                return true;

            ShaderStage stage = ResolveStage(shaderKey);
            ShaderArtifactId artifact = _resolveArtifactId(shaderKey, stage);
            ShaderArtifactId previous = default;
            _runtimeState.TryGetActive(
                shaderKey,
                out previous,
                out _
                );
            if (!_runtimeState.TryBeginCandidate(
                shaderKey,
                artifact,
                lease.Generation
                )
                || !lease.IsCurrent)
            {
                _runtimeState.RejectCandidate(shaderKey, lease.Generation);

                return false;
            }
            // ═══ Downstream candidates are prepared while the old artifact remains
            // ═══ active. Only after the whole dependency chain validates is the
            // ═══ artifact state published.
            ShaderRecompositionResult recomposition = _recompose?.Invoke(
                shaderKey,
                previous,
                artifact,
                lease.Generation
                )
                ?? ShaderRecompositionResult.Empty;
            if (!recomposition.Succeeded
                || !lease.IsCurrent
                || !_runtimeState.TryCommitGeneration(
                    shaderKey,
                    artifact,
                    lease.Generation,
                    recomposition.Programs.Keys.ToArray(),
                    recomposition.Variants.Keys.ToArray()
                    ))
            {
                _runtimeState.RejectCandidate(shaderKey, lease.Generation);
                foreach (ShaderProgramDomainId id in recomposition.Programs.Keys)
                    _runtimeState.RejectProgramCandidate(id, lease.Generation);
                foreach (ShaderProgramVariantDomainId id in recomposition.Variants.Keys)
                    _runtimeState.RejectVariantCandidate(id, lease.Generation);

                return false;
            }

            _publishRecomposition?.Invoke(recomposition);

            return true;
        }

        private static ShaderStage ResolveStage(string path)
            => Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".frag" => ShaderStage.Fragment,
                ".comp" => ShaderStage.Compute,
                ".geom" => ShaderStage.Geometry,
                ".tesc" => ShaderStage.TessellationControl,
                ".tese" => ShaderStage.TessellationEvaluation,
                _ => ShaderStage.Vertex
            };

        private static string NormalizeToSourceKey(string logicalKey)
            => logicalKey.EndsWith(".spv", StringComparison.OrdinalIgnoreCase)
                ? logicalKey[..^4]
                : logicalKey;

        private static string DeriveVertexPath(string shaderKey)
        {
            string normalized = shaderKey.Replace(Path.DirectorySeparatorChar, '/');

            return normalized.EndsWith(".frag", StringComparison.OrdinalIgnoreCase)
                ? $"{shaderKey[..^5]}.vert"
                : shaderKey;
        }
    }

    internal sealed record ShaderRecompositionResult(
        bool                                                                                      Succeeded,
        IReadOnlyDictionary<ShaderProgramDomainId, IShaderProgramDefinition>                      Programs,
        IReadOnlyDictionary<ShaderProgramVariantDomainId, ShaderProgramVariantArtifactDefinition> Variants
        )
    {
        public static ShaderRecompositionResult Empty { get; } =
            new(true,
                new Dictionary<ShaderProgramDomainId, IShaderProgramDefinition>(),
                new Dictionary<ShaderProgramVariantDomainId, ShaderProgramVariantArtifactDefinition>()
            );

        public static ShaderRecompositionResult Failure { get; } =
            new(false,
                new Dictionary<ShaderProgramDomainId, IShaderProgramDefinition>(),
                new Dictionary<ShaderProgramVariantDomainId, ShaderProgramVariantArtifactDefinition>()
            );
    }
}
