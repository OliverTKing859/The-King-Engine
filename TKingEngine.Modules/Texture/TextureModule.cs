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

using TKingEngine.Modules.Graphics;

namespace TKingEngine.Modules.Texture
{
    /// <summary>
    /// Integrates the texture subsystem into the root composition.
    /// </summary>
    internal sealed class TextureModule : IModule
    {
        private readonly ILogger _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(TextureModule);

        public TextureModule(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public string Name => "Texture";
        public ITextureManager Manager { get; private set; } = null!;
        public TextureFacade Facade { get; private set; } = null!;
        public IImageService? ImageService { get; private set; }
        private IGraphicsManager? _graphicsManager;
        private IImageBackendServices _imageBackendServices = null!;
        public void Build()
        {
            _logger.Info(LogCategory, LogContext, "Build started");
            Manager = new TextureManager(_logger);
            Facade = new TextureFacade(Manager);
        }

        public void Config() => _logger.Debug(LogCategory, LogContext, "Config skipped");

        public void Wire(IModuleContext context, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);
            GraphicsModule graphics = context.Get<GraphicsModule>();
            Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
            _graphicsManager = graphics.Manager;
            Manager.AttachDeviceAccessor(() => graphics.Manager.TryGetDevice());
            _imageBackendServices = services.Get<IImageBackendServices>();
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
            ImageService = _imageBackendServices.CreateService(_logger);
            _logger.Debug(LogCategory, LogContext, "Image service activated");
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
            ImageService?.Dispose();
            ImageService = null;
            Facade = null!;
            Manager = null!;
            _graphicsManager = null;
        }
    }
}
