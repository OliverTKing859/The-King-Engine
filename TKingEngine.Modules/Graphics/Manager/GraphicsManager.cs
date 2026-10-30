using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Modules.Graphics.Binding;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;

using GraphicsBackend = TKingEngine.Graphics.Backend.IGraphicsBackend;
using TKingEngine.Graphics.Commands.Encoder;
using TKingEngine.Graphics.Commands.Submission;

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
        private readonly ILogger logger;
        private readonly GraphicsBackendBinding binding;

        private GraphicsBackend?   backend;
        private GraphicsDevice?    graphicsDevice;
        private GraphicsPresenter? graphicsPresenter;

        private GraphicsExtent2D currentExtent;

        private bool isDisposed;
        private IEngineThreadingContext? threading;
        private Action<ulong>? frameCompleted;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsManager(
            ILogger                logger,
            GraphicsBackendBinding binding)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(binding);

            this.logger  = logger;
            this.binding = binding;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GRAPHICS INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);

            if (this.threading is not null)
                throw new InvalidOperationException("Graphics threading context is already bound.");

            this.threading = threading;
        }

        public void Initialize()
        {
            threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(isDisposed, this);


            backend       = binding.PrepareBackend();

            currentExtent = binding.RequireInitialExtent();

            backend.Initialize();
            if (frameCompleted is not null)
                backend.BindFrameCompletionHandler(frameCompleted);

            graphicsDevice    = backend.TryGetDevice();
            graphicsPresenter = backend.TryGetPresenter();
        }

        public void BindFrameCompletionHandler(Action<ulong> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            if (frameCompleted is not null)
                throw new InvalidOperationException("A frame completion handler is already bound.");

            frameCompleted = handler;
            backend?.BindFrameCompletionHandler(handler);
        }

        public GraphicsDevice? TryGetDevice()
        {
            threading?.RequireRole(ThreadRole.Render);
            return graphicsDevice;
        }

        public GraphicsPresenter? TryGetPresenter()
        {
            threading?.RequireRole(ThreadRole.Render);
            return graphicsPresenter;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // COMMAND SUBMISSION
        // ════════════════════════════════════════════════════════════════════════════════
        public GraphicsCommandEncoder CreateCommandEncoder()
        {
            threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(isDisposed, this);
            return graphicsDevice?.CreateCommandEncoder()
                ?? throw new InvalidOperationException("The graphics device is not initialized.");
        }

        public void Submit(GraphicsSubmission submission)
        {
            threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(isDisposed, this);

            ArgumentNullException.ThrowIfNull(submission);

            (graphicsPresenter ?? throw new InvalidOperationException("The graphics presenter is not initialized.")).Present(submission);
        }

        public void ReleaseResourceBindings()
        {
            if (isDisposed)
                return;

            threading?.RequireRole(ThreadRole.Render);
            backend?.ReleaseResourceBindings();
        }

        public void Resize(GraphicsExtent2D extent)
        {
            threading?.RequireRole(ThreadRole.Render);
            ObjectDisposedException.ThrowIf(isDisposed, this);

            currentExtent = extent;

            logger.Info(LogCategory.Module, nameof(GraphicsManager),
                $"DIAGNOSTIC GRAPHICS RESIZE | Timestamp={System.Diagnostics.Stopwatch.GetTimestamp()} | " +
                $"Width={extent.Width} | Height={extent.Height} | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | " +
                $"ThreadId={Environment.CurrentManagedThreadId}");

            graphicsPresenter?.Resize(extent);
        }

        /// <inheritdoc/>
        public void RequestPipelineInvalidation(string vertexShaderLogicalPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(vertexShaderLogicalPath);
            // No thread-role check: this may be called from a background compilation thread.
            backend?.RequestPipelineInvalidation(vertexShaderLogicalPath);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

            threading?.RequireRole(ThreadRole.Render);

            backend?.Dispose();
            backend           = null;
            graphicsDevice    = null;
            graphicsPresenter = null;

            isDisposed = true;

            logger.Info(
                LogCategory.Render,
                nameof(GraphicsManager),
                "Graphics manager disposed."
            );
        }
    }
}
