using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;
using TKingEngine.Internal.Mesh.Data;
using TKingEngine.Internal.Texture.Data;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Modules.Graphics.Contracts;

using TKingEngine.Internal.Assets;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Core.Module;
using TKingEngine.Core.Services;
using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Internal.Image;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Texture.Facade;
using TKingEngine.Modules.Texture.Manager;
using TKingEngine.Modules.Texture.Loader;


using TKingEngine.Modules.Texture.Contracts;
using TKingEngine.Modules.Assets.Contracts;

namespace TKingEngine.Modules.Texture
{
    /// <summary>
    /// Integrates the texture subsystem into the root composition.
    /// </summary>
    internal sealed class TextureModule : IModule,
        ITextureServices,
        ITextureRenderDataProvider,
        IAssetTypeContributor,
        ITextureAssetServices
    {
        private readonly ILogger _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(TextureModule);

        public TextureModule(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public string Name => "Texture";
        public IReadOnlyCollection<string> Dependencies { get; } = ["Assets", "Graphics"];
        public TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => Manager is not null && Manager.RequiresRenderDisposal
                ? TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Render
                : TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Platform;
        public ITextureManager Manager { get; private set; } = null!;
        public TextureFacade Facade { get; private set; } = null!;
        public ITexture Texture => Facade;
        public IImageService? ImageService { get; private set; }
        private IAssetLoader _assetLoader = null!;
        private IImageBackendServices _imageBackendServices = null!;
        public void Build()
        {
            _logger.Info(LogCategory, LogContext, "Build started");
            Manager = new TextureManager(_logger);
            Facade = new TextureFacade(Manager);
        }

        public void Configure(IServiceContext services)
        {
            _assetLoader = services.Get<IAssetLoader>();
            _logger.Debug(LogCategory, LogContext, "Configure accepted");
        }

        public void Wire(IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);
            IGraphicsDeviceProvider graphics = services.Get<IGraphicsDeviceProvider>();
            Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
            Manager.AttachDeviceAccessor(graphics.TryGetDevice);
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

        public void Disposed()
        {
            ImageService?.Dispose();
            ImageService = null;
            Manager?.Dispose();
            Facade = null!;
            Manager = null!;
        }

        public TextureRenderData CaptureRenderData(ITexture texture)
            => Manager.CaptureRenderData(texture);

        public GraphicsResourceSet? CreateResourceSet(
            IReadOnlyDictionary<string, TextureRenderData> textures)
            => Manager.CreateResourceSet(textures);

        public void RegisterAssetTypes(IAssetTypeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            var loader = CreateTextureLoader(_assetLoader);
            registry.Register<ITexture>(loader.Load);
        }

        public TextureImageData LoadImage(string path, IAssetLoader loader)
            => CreateTextureLoader(loader).LoadImage(path);

        public ITexture CreateTexture(string name, TextureImageData image)
            => CreateTextureLoader(_assetLoader).Create(name, image);

        public ITexture CreateFallbackTexture()
            => new TextureFacade(Manager, Manager.CreateLogical(
                "tke:generated/debug_block", 2, 2, TextureFormat.Rgba8Unorm, 1,
                new byte[] { 255, 0, 255, 255, 0, 0, 0, 255, 0, 0, 0, 255, 255, 0, 255, 255 }));

        public TextureSamplerCapabilities GetSamplerCapabilities()
            => Manager.GetSamplerCapabilities();

        public ITextureSamplerPreparationState PrepareSamplers(IReadOnlyCollection<TextureSamplerSettings> profiles)
            => Manager.PrepareSamplers(profiles);

        private TextureLoader CreateTextureLoader(IAssetLoader loader)
            => new(
                _logger,
                loader,
                Manager,
                () => ImageService
                    ?? throw new InvalidOperationException("The image service is not active."));
    }
}
