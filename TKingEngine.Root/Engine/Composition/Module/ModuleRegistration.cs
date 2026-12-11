using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Core.Orchestrator;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.Settings;

using TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.Settings;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Settings;

using TKingEngine.Modules.Configuration;
using TKingEngine.Root.Engine.Configuration;
using TKingEngine.Modules.Window.Config;
using TKingEngine.Modules.Input.Config;
using TKingEngine.Modules.Graphics.Config;

using TKingEngine.Root.Engine.Modules;
using TKingEngine.Infrastructure.ShaderCompiler.Shaderc;
using TKingEngine.Infrastructure.ShaderCompiler.Reflection;

using EngineGraphicsConfig = TKingEngine.Internal.Graphics.Config.GraphicsConfig;
using EngineInputConfig    = TKingEngine.Internal.Input.Backend.Config.InputConfig;
using EngineWindowConfig   = TKingEngine.Internal.Window.Config.WindowConfig;


namespace TKingEngine.Root.Engine.Composition.Module;

/// <summary>Creates and registers the modules that make up one engine composition.</summary>
internal sealed class ModuleRegistration
{
    private readonly ILogger _logger;

    public ModuleRegistration(ILogger logger)
        => this._logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public EngineModules Register(
        EngineOrchestrator orchestrator
        )
    {
        ArgumentNullException.ThrowIfNull(orchestrator);

        // Configuration folders are resolved by the engine; the game supplies no paths.
        ConfigurationRoots configurationRoots = ConfigurationRootResolver.ResolveDefault(_logger);
        var configuration = new ConfigModule(configurationRoots, _logger);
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
                new SilkNetWindowSettings(),
                new EngineWindowConfig(),
                windowConfiguration),
            inputConfiguration,
            new InputModule(_logger, new SilkNetInputSettings(), new EngineInputConfig(), inputConfiguration),
            new CursorModule(_logger, new SilkNetCursorSettings()),
            // Concrete compiler selection is composition wiring; ShaderModule consumes only IShaderCompiler.
             new ShaderModule(_logger, new ShadercShaderCompiler(), new SpirvShaderReflector()),
            graphicsConfiguration,
            new GraphicsModule(_logger, new VulkanSettings(), new EngineGraphicsConfig(), graphicsConfiguration),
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
