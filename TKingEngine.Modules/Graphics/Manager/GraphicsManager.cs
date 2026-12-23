using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Threading;

using TKingEngine.Modules.Graphics.Binding;
using TKingEngine.Modules.Graphics.Contracts;

using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Commands.Submission;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;

using GraphicsBackend = TKingEngine.Infrastructure.Graphics.Backend.IGraphicsBackend;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Coordinates the active graphics backend across the current runtime lifecycle.
    /// </summary>
    /// <remarks>
    ///     Acts as a graphics lifecycle and composition adapter for the existing runtime path.
    ///     It is not the renderer, not a scene system, and not the owner of shader-domain logic.
    ///     As the graphics blueprint evolves, this manager remains the engine-side entry point that can
    ///     coordinate a future <c>GraphicsDevice</c>, <c>GraphicsSurface</c>, and <c>GraphicsPresenter</c>
    ///     without becoming the GPU system itself.
    /// </remarks>
    internal sealed class GraphicsManager : IGraphicsManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger                _logger;
        private readonly GraphicsBackendBinding _binding;

        private GraphicsBackend?   _backend;
        private GraphicsDevice?    _graphicsDevice;
        private GraphicsPresenter? _graphicsPresenter;

        private GraphicsExtent2D _currentExtent;

        private bool                     _isDisposed;
        private bool                     _renderInitializationStarted;
        private IEngineThreadingContext? _threading;
        private Action<ulong>?           _frameCompleted;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public bool RequiresRenderDisposal
            => _renderInitializationStarted || _graphicsDevice is not null || _graphicsPresenter is not null;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsManager(
            ILogger                logger,
            GraphicsBackendBinding binding
        )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(binding);

            this._logger  = logger;
            this._binding = binding;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GRAPHICS INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this._threading is not null)
                throw new InvalidOperationException(
                    "Graphics threading context is already bound."
                );

            this._threading = threading;
        }

        public void Initialize()
        {
            _threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            _renderInitializationStarted = true;

            _backend       = _binding.PrepareBackend();

            _currentExtent = _binding.RequireInitialExtent();

            _backend.Initialize();
            if (_frameCompleted is not null)
                _backend.BindFrameCompletionHandler(_frameCompleted);

            _graphicsDevice    = _backend.TryGetDevice();
            _graphicsPresenter = _backend.TryGetPresenter();
        }

        public void BindFrameCompletionHandler(Action<ulong> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            if (_frameCompleted is not null)
                throw new InvalidOperationException(
                    "A frame completion handler is already bound."
                );

            _frameCompleted = handler;
            _backend?.BindFrameCompletionHandler(handler);
        }

        public GraphicsDevice? TryGetDevice()
        {
            _threading?.RequireRole(ThreadRole.Render);

            return _graphicsDevice;
        }

        public GraphicsPresenter? TryGetPresenter()
        {
            _threading?.RequireRole(ThreadRole.Render);

            return _graphicsPresenter;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // COMMAND SUBMISSION
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsCommandEncoder CreateCommandEncoder()
        {
            _threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            return _graphicsDevice?.CreateCommandEncoder()
                ?? throw new InvalidOperationException(
                    "The graphics device is not initialized."
                );
        }

        public void Submit(GraphicsSubmission submission)
        {
            _threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            ArgumentNullException.ThrowIfNull(submission);

            (_graphicsPresenter ?? throw new InvalidOperationException(
                "The graphics presenter is not initialized."
                )
            ).Present(submission);
        }

        public void ReleaseResourceBindings()
        {
            if (_isDisposed)
                return;

            _threading?.RequireRole(ThreadRole.Render);
            _backend?.ReleaseResourceBindings();
        }

        public void Resize(GraphicsExtent2D extent)
        {
            _threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            _currentExtent = extent;

            _logger.Info(LogCategory.Module, nameof(GraphicsManager),
                $"DIAGNOSTIC GRAPHICS RESIZE | Timestamp={System.Diagnostics.Stopwatch.GetTimestamp()} | " +
                $"Width={extent.Width} | Height={extent.Height} | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | " +
                $"ThreadId={Environment.CurrentManagedThreadId}"
            );

            _graphicsPresenter?.Resize(extent);
        }

        /// <inheritdoc/>
        public void RequestPipelineInvalidation(string vertexShaderLogicalPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(vertexShaderLogicalPath);
            // ═══ No thread-role check: this may be called from a background compilation thread.
            _backend?.RequestPipelineInvalidation(vertexShaderLogicalPath);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_isDisposed)
                return;

            if (RequiresRenderDisposal)
                _threading?.RequireRole(ThreadRole.Render);

            _backend?.Dispose();
            _backend           = null;
            _graphicsDevice    = null;
            _graphicsPresenter = null;

            _isDisposed = true;

            _logger.Info(
                LogCategory.Render,
                nameof(GraphicsManager),
                "Graphics manager disposed."
            );
        }
    }
}
