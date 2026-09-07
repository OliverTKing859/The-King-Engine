using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Graphics.Backend;
using TKingEngine.Graphics.Data;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Owns the selected graphics backend and coordinates its lifecycle.
    /// </summary>
    internal sealed class GraphicsManager : IGraphicsManager
    {
        private readonly IGraphicsBackendFactory backendFactory;
        private readonly GraphicsSettings        settings;
        private readonly GraphicsConfig          config;
        private readonly ILogger                 logger;

        private IGraphicsBackend? backend;
        private GraphicsExtent    currentExtent;
        private bool isDisposed;

        public string BackendName => backend?.Name ?? "Unconfigured";

        public bool IsInitialized { get; private set; }

        public GraphicsManager(
            IGraphicsBackendFactory backendFactory,
            GraphicsSettings        settings,
            GraphicsConfig          config,
            ILogger                 logger
        )
        {
            ArgumentNullException.ThrowIfNull(backendFactory);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(config);
            ArgumentNullException.ThrowIfNull(logger);

            this.backendFactory = backendFactory;
            this.settings       = settings;
            this.config         = config;
            this.logger         = logger;
        }

        public void AttachSurface(GraphicsSurfaceInfo surface)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (backend is not null)
                throw new InvalidOperationException("A graphics surface is already attached.");

            if (surface.InitialExtent.IsEmpty)
                throw new ArgumentException("The initial graphics surface extent cannot be empty.", nameof(surface));

            backend = backendFactory.Create(settings, config, surface, logger);
            currentExtent = surface.InitialExtent;
        }

        public void Initialize()
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (IsInitialized)
                return;

            if (backend is null)
                throw new InvalidOperationException("A graphics surface must be attached before initialization.");

            backend.Initialize();
            IsInitialized = true;

            logger.Info(
                LogCategory.Render,
                nameof(GraphicsManager),
                $"Graphics backend initialized: '{BackendName}'"
            );
        }

        public void Render(GraphicsFrame frame)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            if (!IsInitialized || backend is null)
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

            IsInitialized = false;
            isDisposed = true;

            logger.Info(
                LogCategory.Render,
                nameof(GraphicsManager),
                "Graphics manager disposed."
            );
        }
    }
}
