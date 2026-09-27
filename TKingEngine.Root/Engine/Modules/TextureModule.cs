using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Internal.Image;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Graphics.Manager;
using TKingEngine.Modules.Texture.Facade;
using TKingEngine.Modules.Texture.Manager;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    /// Integrates the texture subsystem into the root composition.
    /// </summary>
    internal sealed class TextureModule : IModule
    {
        private readonly ILogger logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(TextureModule);

        public TextureModule(ILogger logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public string Name => "Texture";
        public ITextureManager Manager { get; private set; } = null!;
        public TextureFacade Facade { get; private set; } = null!;
        public IImageService? ImageService { get; private set; }
        private IGraphicsManager? graphicsManager;
        private IImageBackendServices imageBackendServices = null!;
        public void Build()
        {
            logger.Info(LogCategory, LogContext, "Build started");
            Manager = new TextureManager(logger);
            Facade = new TextureFacade(Manager);
        }

        public void Config() => logger.Debug(LogCategory, LogContext, "Config skipped");

        public void Wire(IModuleContext context, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);
            GraphicsModule graphics = context.Get<GraphicsModule>();
            Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
            graphicsManager = graphics.Manager;
            Manager.AttachDeviceAccessor(() => graphics.Manager.TryGetDevice());
            imageBackendServices = services.Get<IImageBackendServices>();
        }

        public void Validate()
        {
            if (Manager is null)
                throw new InvalidOperationException("The texture manager was not built.");
            if (Facade is null)
                throw new InvalidOperationException("The texture facade was not built.");
        }

        public void Activate()
        {
            ImageService = imageBackendServices.CreateService(logger);
            logger.Debug(LogCategory, LogContext, "Image service activated");
        }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            registry.RegisterRenderInitializable(Manager);
        }

        public void Shutdown()
        {
            // Texture runtime work is owned by the Render runtime, stopped before this phase.
        }

        public void Dispose()
        {
            graphicsManager?.ReleaseResourceBindings();
            Facade?.Dispose();
            ImageService?.Dispose();
            ImageService = null;
            Facade = null!;
            Manager = null!;
            graphicsManager = null;
        }
    }
}
