using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Core.HotReload;

using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Graphics.Manager;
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
        private static readonly HashSet<string> ShaderExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".vert", ".frag", ".comp", ".geom", ".tesc", ".tese" };

        private static readonly LogCategory LogCategory = LogCategory.Module;
        private static readonly string LogContext = nameof(ShaderHotReloadCoordinator);

        private readonly ILogger _logger;
        private readonly IAssetLoader _assetLoader;
        private readonly IShaderLoader _shaderLoader;
        private readonly IGraphicsManager _graphicsManager;
        private readonly CancellationToken _shutdownToken;
        private readonly TimeSpan? _debounceWindow;
        private readonly Func<string, bool>? _isAccessible;
        private readonly ShaderDependencyIndex? _dependencyIndex;
        private readonly ShaderReloadGenerationStore _generations;

        private readonly List<(ResourceWatcher Watcher, ResourceChangeStabilizer Stabilizer, string Root)> _watchers = new();
        private bool _disposed;

        public ShaderHotReloadCoordinator(
            ILogger logger,
            IAssetLoader assetLoader,
            IShaderLoader shaderLoader,
            IGraphicsManager graphicsManager,
            CancellationToken shutdownToken,
            ShaderDependencyIndex? dependencyIndex = null,
            ShaderReloadGenerationStore? generations = null)
            : this(logger, assetLoader, shaderLoader, graphicsManager, shutdownToken,
                    debounceWindow: null, isAccessible: null, dependencyIndex, generations)
        { }

        internal ShaderHotReloadCoordinator(
            ILogger logger,
            IAssetLoader assetLoader,
            IShaderLoader shaderLoader,
            IGraphicsManager graphicsManager,
            CancellationToken shutdownToken,
            TimeSpan? debounceWindow,
            Func<string, bool>? isAccessible,
            ShaderDependencyIndex? dependencyIndex = null,
            ShaderReloadGenerationStore? generations = null)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(assetLoader);
            ArgumentNullException.ThrowIfNull(shaderLoader);
            ArgumentNullException.ThrowIfNull(graphicsManager);

            _logger = logger;
            _assetLoader = assetLoader;
            _shaderLoader = shaderLoader;
            _graphicsManager = graphicsManager;
            _shutdownToken = shutdownToken;
            _debounceWindow = debounceWindow;
            _isAccessible = isAccessible;
            _dependencyIndex = dependencyIndex;
            _generations = generations ?? new ShaderReloadGenerationStore();
        }

        public void Watch(string assetsRoot)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetsRoot);
            ObjectDisposedException.ThrowIf(_disposed, this);

            string root = Path.GetFullPath(assetsRoot);
            if (!Directory.Exists(root))
                return;

            var stabilizer = new ResourceChangeStabilizer(
                root,
                change => OnStabilized(root, change),
                debounceWindow: _debounceWindow,
                isAccessible: _isAccessible,
                failed: ex => _logger.Error(LogCategory, LogContext,
                    $"Stabilizer failure for '{root}'.", ex));

            var watcher = new ResourceWatcher(
                root,
                "*.*",
                stabilizer.Observe,
                ex => _logger.Error(LogCategory, LogContext,
                    $"Watcher error for '{root}'.", ex));

            _watchers.Add((watcher, stabilizer, root));
            watcher.Start();
            _logger.Info(LogCategory, LogContext, $"Shader hot-reload watching: '{root}'.");
        }

        public void StopAll()
        {
            foreach (var (watcher, _, _) in _watchers)
                watcher.Stop();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            foreach (var (watcher, stabilizer, _) in _watchers)
            {
                watcher.Dispose();
                stabilizer.Dispose();
            }

            _watchers.Clear();
        }

        private void OnStabilized(string assetsRoot, StableResourceChange change)
        {
            if (_shutdownToken.IsCancellationRequested)
                return;

            string physicalPath = Path.GetFullPath(Path.Combine(assetsRoot, change.Path));
            if (!_assetLoader.TryGetLogicalPath(physicalPath, out string? rawLogicalKey)
                || rawLogicalKey is null)
            {
                _logger.Debug(LogCategory, LogContext,
                    $"File changed but is not tracked: '{physicalPath}'. Skipping.");
                return;
            }

            string shaderKey = NormalizeToSourceKey(rawLogicalKey);
            string ext = Path.GetExtension(shaderKey.Replace(Path.DirectorySeparatorChar, '/')).ToLowerInvariant();
            if (!ShaderExtensions.Contains(ext))
                return;

            if (change.ChangeType == ResourceChangeType.Deleted)
            {
                _logger.Error(LogCategory, LogContext,
                    $"Shader source was deleted: '{shaderKey}'. The last known-good version remains active.");
                return;
            }

            IReadOnlyList<string> affected = _dependencyIndex?.FindAffectedRoots(shaderKey)
                ?? new[] { shaderKey };
            if (affected.Count == 0)
                affected = new[] { shaderKey };

            foreach (string root in affected)
            {
                _logger.Info(LogCategory, LogContext,
                    $"Shader change detected: '{shaderKey}', affected root '{root}' — scheduling generation.");
                ShaderReloadLease lease = _generations.Begin(root);
                _ = Task.Run(() => ReloadShader(root, lease), lease.CancellationToken);
            }
        }

        private void ReloadShader(string shaderKey, ShaderReloadLease lease)
        {
            using (lease)
            {
            if (_shutdownToken.IsCancellationRequested || lease.CancellationToken.IsCancellationRequested)
                return;

            try
            {
                _shaderLoader.Reload(
                    shaderKey,
                    lease.CancellationToken,
                    () => lease.IsCurrent && !_shutdownToken.IsCancellationRequested);
                if (!lease.IsCurrent || lease.CancellationToken.IsCancellationRequested)
                {
                    _logger.Debug(LogCategory, LogContext,
                        $"Discarding stale shader reload result for '{shaderKey}' generation {lease.Generation}.");
                    return;
                }
                string vertexPath = DeriveVertexPath(shaderKey);
                _graphicsManager.RequestPipelineInvalidation(vertexPath);

                _logger.Info(LogCategory, LogContext,
                    $"Shader reload completed: '{shaderKey}'. " +
                    $"Pipeline invalidation requested for '{vertexPath}'.");
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                _logger.Error(LogCategory, LogContext,
                    $"Shader reload FAILED for '{shaderKey}'. " +
                    "The last known-good shader and pipeline remain active.", ex);
            }
            }
        }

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
}
