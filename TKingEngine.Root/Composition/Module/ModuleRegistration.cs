using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Core.Orchestrator;
using TKingEngine.Composition.Modules.Contracts;
using TKingEngine.Composition.Modules.Contracts.Assets;
using TKingEngine.Composition.Modules.Contracts.Rendering;
using TKingEngine.Composition.Modules.Contracts.Configuration;
using TKingEngine.Composition.Services.Registry;

using TKingEngine.Modules.Configuration;
using TKingEngine.Modules.Assets;
using TKingEngine.Modules.Camera;
using TKingEngine.Modules.Cursor;
using TKingEngine.Modules.Graphics;
using TKingEngine.Modules.Input;
using TKingEngine.Modules.Material;
using TKingEngine.Modules.Mesh;
using TKingEngine.Modules.Renderer;
using TKingEngine.Modules.Shader;
using TKingEngine.Modules.Texture;
using TKingEngine.Modules.Time;
using TKingEngine.Modules.Window;
using TKingEngine.UI;
using TKingEngine.Root.Bootstrap;
using TKingEngine.Infrastructure.ShaderCompiler.Shaderc;
using TKingEngine.Infrastructure.ShaderCompiler.Reflection;
using TKingEngine.Internal.Core.Overlay;

using EngineGraphicsConfig = TKingEngine.Internal.Graphics.Config.GraphicsConfig;
using EngineInputConfig = TKingEngine.Internal.Input.Backend.Config.InputConfig;
using EngineWindowConfig = TKingEngine.Internal.Window.Config.WindowConfig;


namespace TKingEngine.Root.Composition.Module;

/// <summary>Creates and registers the modules that make up one engine composition.</summary>
internal sealed class ModuleRegistration
{
    private readonly ILogger                 _logger;
    private readonly ConfigurationRoots      _configRoots;
    private readonly ResolvedBootstrapConfig _bootstrapConfig;

    public ModuleRegistration(
        ILogger                 logger,
        ConfigurationRoots      configRoots,
        ResolvedBootstrapConfig bootstrapConfig)
    {
        _logger          = logger          ?? throw new ArgumentNullException(nameof(logger));
        _configRoots     = configRoots     ?? throw new ArgumentNullException(nameof(configRoots));
        _bootstrapConfig = bootstrapConfig ?? throw new ArgumentNullException(nameof(bootstrapConfig));
    }

    public EngineModules Register(
        EngineOrchestrator orchestrator
        )
    {
        ArgumentNullException.ThrowIfNull(orchestrator);

        var configuration = new ConfigModule(_configRoots, _logger);
        var time = new TimeModule(_logger);
        var window = new WindowModule(
            _logger,
            _bootstrapConfig.WindowProvider,
            new EngineWindowConfig());
        var input = new InputModule(
            _logger,
            _bootstrapConfig.InputProvider,
            new EngineInputConfig());
        var cursor = new CursorModule(_logger, _bootstrapConfig.CursorProvider);
        var shader = new ShaderModule(_logger, new ShadercShaderCompiler(), new SpirvShaderReflector());
        var graphics = new GraphicsModule(
            _logger,
            _bootstrapConfig.GraphicsGpuApi,
            new EngineGraphicsConfig());
        var assets = new AssetsModule(_logger);
        var mesh = new MeshModule(_logger);
        var texture = new TextureModule(_logger);
        var material = new MaterialModule(_logger);
        var camera = new CameraModule(_logger);
        var renderer = new RendererModule(_logger);
        var ui = new UIModule(_logger);

        // Modules publish only shared service contracts. No module receives a sibling
        // lifecycle implementation through the module registry.
        IServiceRegistry services = orchestrator.ServiceRegistry;
        services.Register<IConfigurationModuleServices>(configuration);
        services.Register<IConfigurationRuntimeServices>(configuration);
        services.Register<IReadOnlyList<IConfigurationChangeConsumer>>(
            new IConfigurationChangeConsumer[] { window });
        services.Register<IWindowInputServices>(window);
        services.Register<ICursorWindowServices>(window);
        services.Register<IGraphicsWindowServices>(window);
        services.Register<IWindowPlatformServices>(window);
        services.Register<IWindowConfigurationServices>(window);
        services.Register<IInputPlatformServices>(input);
        services.Register<ICursorModuleServices>(cursor);
        services.Register<IGraphicsPlatformServices>(graphics);
        services.Register<IGraphicsDeviceProvider>(graphics);
        services.Register<IGraphicsManagerProvider>(graphics);
        services.Register<IGraphicsPipelineInvalidationSink>(graphics);
        services.Register<IGraphicsDebugState>(graphics);
        services.Register<IShaderModuleServices>(shader);
        services.Register<IShaderBinarySource>(shader);
        services.Register<IAssetLoader>(assets);
        services.Register<IAssetsModuleServices>(assets);
        services.Register<IReadOnlyList<IAssetTypeContributor>>(
            new IAssetTypeContributor[] { texture, shader });
        services.Register<ITextureAssetServices>(texture);
        services.Register<IMeshModuleServices>(mesh);
        services.Register<IMeshRenderDataProvider>(mesh);
        services.Register<ITextureModuleServices>(texture);
        services.Register<ITextureRenderDataProvider>(texture);
        services.Register<IMaterialModuleServices>(material);
        services.Register<ICameraModuleServices>(camera);
        services.Register<IRendererModuleServices>(renderer);
        services.Register<IUIModuleServices>(ui);
        services.Register<IOverlayFrameSource>(ui);

        var modules = new EngineModules(
            configuration,
            time,
            window,
            window,
            input,
            cursor,
            shader,
            graphics,
            assets,
            mesh,
            texture,
            material,
            camera,
            renderer,
            ui);

        orchestrator.Register(configuration);
        orchestrator.Register(time);
        orchestrator.Register(window);
        orchestrator.Register(input);
        orchestrator.Register(cursor);
        orchestrator.Register(shader);
        orchestrator.Register(graphics);
        orchestrator.Register(assets);
        orchestrator.Register(mesh);
        orchestrator.Register(texture);
        orchestrator.Register(material);
        orchestrator.Register(camera);
        orchestrator.Register(ui);
        orchestrator.Register(renderer);

        return modules;
    }
}

internal sealed record EngineModules(
    IConfigurationRuntimeServices Configuration,
    ITimeModuleServices           Time,
    IWindowPlatformServices       Window,
    IWindowConfigurationServices WindowConfiguration,
    IInputPlatformServices        Input,
    ICursorModuleServices         Cursor,
    IShaderModuleServices         Shader,
    IGraphicsPlatformServices    Graphics,
    IAssetsModuleServices         Assets,
    IMeshModuleServices           Mesh,
    ITextureModuleServices        Texture,
    IMaterialModuleServices       Material,
    ICameraModuleServices         Camera,
    IRendererModuleServices       Renderer,
    IUIModuleServices             UI
);
