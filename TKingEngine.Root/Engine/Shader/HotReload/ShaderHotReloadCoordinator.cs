using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Core.HotReload;

using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Graphics.Manager;
using TKingEngine.Modules.Shader.Loader;

namespace TKingEngine.Root.Engine.Shader.HotReload
{
    /// <summary>
    ///     Watches registered asset roots for shader source changes, recompiles affected
    ///     shaders on a background thread, updates the shader registry, and then requests
    ///     pipeline invalidation so the render thread recreates any affected Vulkan pipelines.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <b>Threading contract:</b>
    ///         <list type="bullet">
    ///             <item>File-system callbacks arrive on the OS watcher thread. They do no GPU work.</item>
    ///             <item>Recompilation runs on a <see cref="Task.Run"/> thread pool thread.</item>
    ///             <item>The shader registry write from recompilation happens before the
    ///             <see cref="IGraphicsManager.RequestPipelineInvalidation"/> call, which enqueues
    ///             to a <see cref="System.Collections.Concurrent.ConcurrentQueue{T}"/>.
    ///             The render thread dequeues and reads the registry in a later frame, providing
    ///             the required happens-before guarantee without explicit locking here.</item>
    ///             <item>GPU resource disposal uses <c>vkDeviceWaitIdle</c> on the render thread.</item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         <b>Failure handling:</b> compilation failures are logged and do not modify the
    ///         shader registry or request pipeline invalidation. The last known-good rendering
    ///         state remains active.
    ///     </para>
    /// </remarks>
    internal sealed class ShaderHotReloadCoordinator : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        private static readonly HashSet<string> ShaderExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".vert", ".frag", ".comp", ".geom", ".tesc", ".tese" };

        private static readonly LogCategory LogCategory = LogCategory.Module;
        private static readonly string      LogContext  = nameof(ShaderHotReloadCoordinator);

        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger           _logger;
        private readonly IAssetLoader      _assetLoader;
        private readonly IShaderLoader     _shaderLoader;
        private readonly IGraphicsManager  _graphicsManager;
        private readonly CancellationToken _shutdownToken;
        private readonly TimeSpan?         _debounceWindow;
        private readonly Func<string, bool>? _isAccessible;

        private readonly List<(ResourceWatcher Watcher, ResourceChangeStabilizer Stabilizer, string Root)> _watchers = new();
        private bool _disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTORS
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderHotReloadCoordinator(
            ILogger          logger,
            IAssetLoader     assetLoader,
            IShaderLoader    shaderLoader,
            IGraphicsManager graphicsManager,
            CancellationToken shutdownToken)
            : this(logger, assetLoader, shaderLoader, graphicsManager, shutdownToken,
                   debounceWindow: null, isAccessible: null)
        { }

        /// <summary>Extended constructor for testing: allows injecting debounce window and accessibility check.</summary>
        internal ShaderHotReloadCoordinator(
            ILogger           logger,
            IAssetLoader      assetLoader,
            IShaderLoader     shaderLoader,
            IGraphicsManager  graphicsManager,
            CancellationToken shutdownToken,
            TimeSpan?         debounceWindow,
            Func<string, bool>? isAccessible)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(assetLoader);
            ArgumentNullException.ThrowIfNull(shaderLoader);
            ArgumentNullException.ThrowIfNull(graphicsManager);

            this._logger          = logger;
            this._assetLoader     = assetLoader;
            this._shaderLoader    = shaderLoader;
            this._graphicsManager = graphicsManager;
            this._shutdownToken   = shutdownToken;
            this._debounceWindow  = debounceWindow;
            this._isAccessible    = isAccessible;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Begins watching <paramref name="assetsRoot"/> (an <c>assets/</c> directory)
        ///     for shader source file changes. No-op when the directory does not exist.
        /// </summary>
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

        /// <summary>Stops all watchers without disposing them, so no further change events fire.</summary>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // WATCHER CALLBACK
        // ════════════════════════════════════════════════════════════════════════════════
        private void OnStabilized(string assetsRoot, StableResourceChange change)
        {
            if (_shutdownToken.IsCancellationRequested)
                return;

            // Deleted files cannot be recompiled; ignore them.
            if (change.ChangeType == ResourceChangeType.Deleted)
                return;

            string physicalPath = Path.GetFullPath(Path.Combine(assetsRoot, change.Path));

            // Map physical path back to the logical key that was registered when first loaded.
            if (!_assetLoader.TryGetLogicalPath(physicalPath, out string? rawLogicalKey)
                || rawLogicalKey is null)
            {
                _logger.Debug(LogCategory, LogContext,
                    $"File changed but is not tracked: '{physicalPath}'. Skipping.");
                return;
            }

            // Normalise .spv files to their source shader key (e.g., imgui.vert.spv → imgui.vert).
            string shaderKey = NormalizeToSourceKey(rawLogicalKey);

            // Filter: only handle recognised shader extensions.
            string ext = Path.GetExtension(shaderKey.Replace(Path.DirectorySeparatorChar, '/')).ToLowerInvariant();
            if (!ShaderExtensions.Contains(ext))
                return;

            _logger.Info(LogCategory, LogContext,
                $"Shader change detected: '{shaderKey}' — scheduling recompilation.");

            Task.Run(() => ReloadShader(shaderKey), _shutdownToken);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RELOAD
        // ════════════════════════════════════════════════════════════════════════════════
        private void ReloadShader(string shaderKey)
        {
            if (_shutdownToken.IsCancellationRequested)
                return;

            try
            {
                _shaderLoader.Reload(shaderKey);

                // Pipelines are cached by vertex-shader path. Derive it so the right
                // pipelines are invalidated whether a .vert or .frag file changed.
                string vertexPath = DeriveVertexPath(shaderKey);

                _graphicsManager.RequestPipelineInvalidation(vertexPath);

                _logger.Info(LogCategory, LogContext,
                    $"Shader reload completed: '{shaderKey}'. " +
                    $"Pipeline invalidation requested for '{vertexPath}'.");
            }
            catch (OperationCanceledException) { /* engine shutting down */ }
            catch (Exception ex)
            {
                _logger.Error(LogCategory, LogContext,
                    $"Shader reload FAILED for '{shaderKey}'. " +
                    "The last known-good shader and pipeline remain active.", ex);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PATH HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Strips a trailing <c>.spv</c> extension so the logical key matches the
        ///     source-shader entry in the registry (e.g., <c>imgui.vert.spv → imgui.vert</c>).
        /// </summary>
        private static string NormalizeToSourceKey(string logicalKey)
            => logicalKey.EndsWith(".spv", StringComparison.OrdinalIgnoreCase)
                ? logicalKey[..^4]
                : logicalKey;

        /// <summary>
        ///     Derives the vertex-shader logical path that is used as the pipeline cache key.
        ///     Fragment or other non-vertex paths are mapped to their corresponding vertex path.
        /// </summary>
        private static string DeriveVertexPath(string shaderKey)
        {
            string normalized = shaderKey.Replace(Path.DirectorySeparatorChar, '/');

            if (normalized.EndsWith(".frag", StringComparison.OrdinalIgnoreCase))
                return $"{shaderKey[..^5]}.vert";

            return shaderKey; // .vert, .comp, etc.: used directly
        }
    }
}
