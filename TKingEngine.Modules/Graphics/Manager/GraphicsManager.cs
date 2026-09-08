using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Modules.Graphics.Binding;

using TKingEngine.Graphics.Data;

using GraphicsBackend = TKingEngine.Graphics.Backend.IGraphicsBackend;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Coordinates the active graphics backend across the runtime lifecycle.
    /// </summary>
    internal sealed class GraphicsManager : IGraphicsManager
    {
        private readonly ILogger logger;
        private readonly GraphicsBackendBinding binding;

        private GraphicsBackend? backend;
        private GraphicsExtent currentExtent;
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

        public void Dispose()
        {
            if (isDisposed)
                return;

            backend?.Dispose();
            backend = null;

            isDisposed = true;

            logger.Info(
                LogCategory.Render,
                nameof(GraphicsManager),
                "Graphics manager disposed."
            );
        }
    }
}
