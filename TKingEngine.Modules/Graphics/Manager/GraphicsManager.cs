using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Modules.Graphics.Binding;

using TKingEngine.Graphics.Legacy;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;

using GraphicsBackend = TKingEngine.Graphics.Backend.IGraphicsBackend;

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
        private readonly ILogger logger;
        private readonly GraphicsBackendBinding binding;

        private GraphicsBackend? backend;
        private GraphicsDevice? graphicsDevice;
        private GraphicsPresenter? graphicsPresenter;
        private GraphicsExtent2D currentExtent;
        private bool isDisposed;

        public GraphicsManager(
            ILogger logger,
            GraphicsBackendBinding binding)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(binding);

            this.logger = logger;
            this.binding = binding;
        }

        public void Initialize()
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            backend = binding.PrepareBackend();

            currentExtent = binding.RequireInitialExtent();

            backend.Initialize();

            graphicsDevice = backend.TryGetDevice();
            graphicsPresenter = backend.TryGetPresenter();
        }

        public void Render(GraphicsFrame frame)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (backend is null)
                throw new InvalidOperationException("The graphics backend is not initialized.");

            if (frame.Extent != currentExtent)
            {
                backend.Resize(frame.Extent);
                currentExtent = frame.Extent;
            }

            backend.RenderFrame(frame);
        }

        public GraphicsDevice? TryGetDevice()
            => graphicsDevice;

        public void Dispose()
        {
            if (isDisposed)
                return;

            backend?.Dispose();
            backend = null;
            graphicsDevice = null;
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
