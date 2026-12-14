using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Core.Orchestrator;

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
using TKingEngine.Modules.Window.Config;
using TKingEngine.Modules.Input.Config;
using TKingEngine.Modules.Graphics.Config;

using TKingEngine.Infrastructure.ShaderCompiler.Shaderc;
using TKingEngine.Infrastructure.ShaderCompiler.Reflection;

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
        var windowConfiguration = new WindowConfigurationService(
            _logger,
            () => configuration.Configuration,
            new EngineWindowConfig(),
            configuration.ConfigurationService.PersistSection);
        var inputConfiguration = new InputConfigurationService(
            () => configuration.Configuration,
            new EngineInputConfig());
        var graphicsConfiguration = new GraphicsConfigurationService(
            () => configuration.Configuration,
            new EngineGraphicsConfig());
        var modules = new EngineModules(
            configuration,
            new TimeModule(_logger),
            windowConfiguration,
            new WindowModule(
                _logger,
                _bootstrapConfig.WindowProvider,
                new EngineWindowConfig(),
                windowConfiguration),
            inputConfiguration,
            new InputModule(_logger, _bootstrapConfig.InputProvider, new EngineInputConfig(), inputConfiguration),
            new CursorModule(_logger, _bootstrapConfig.CursorProvider),
            // Concrete compiler selection is composition wiring; ShaderModule consumes only IShaderCompiler.
             new ShaderModule(_logger, new ShadercShaderCompiler(), new SpirvShaderReflector()),
            graphicsConfiguration,
            new GraphicsModule(_logger, _bootstrapConfig.GraphicsGpuApi, new EngineGraphicsConfig(), graphicsConfiguration),
            new AssetsModule(_logger),
            new MeshModule(_logger),
            new TextureModule(_logger),
            new MaterialModule(_logger),
            new CameraModule(_logger),
            new RendererModule(_logger),
            new UIModule(_logger));

        orchestrator.Register(modules.Configuration);
        orchestrator.Register(modules.Time);
        orchestrator.Register(modules.Window);
        orchestrator.Register(modules.Input);
        orchestrator.Register(modules.Cursor);
        orchestrator.Register(modules.Shader);
        orchestrator.Register(modules.Graphics);
        orchestrator.Register(modules.Assets);
        orchestrator.Register(modules.Mesh);
        orchestrator.Register(modules.Texture);
        orchestrator.Register(modules.Material);
        orchestrator.Register(modules.Camera);
        orchestrator.Register(modules.UI);
        orchestrator.Register(modules.Renderer);

        return modules;
    }
}

internal sealed record EngineModules(
    ConfigModule                 Configuration,
    TimeModule                   Time,
    WindowConfigurationService   WindowConfiguration,
    WindowModule                 Window,
    InputConfigurationService    InputConfiguration,
    InputModule                  Input,
    CursorModule                 Cursor,
    ShaderModule                 Shader,
    GraphicsConfigurationService GraphicsConfiguration,
    GraphicsModule               Graphics,
    AssetsModule                 Assets,
    MeshModule                   Mesh,
    TextureModule                Texture,
    MaterialModule               Material,
    CameraModule                 Camera,
    RendererModule               Renderer,
    UIModule                     UI
);
