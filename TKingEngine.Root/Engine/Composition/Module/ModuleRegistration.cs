using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Core.Orchestrator;

using TKingEngine.Graphics.Integration.Vulkan.Settings;

using TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.Integration.SilkNet.Settings;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Settings;

using TKingEngine.Modules.Configuration;
using TKingEngine.Modules.Window.Config;
using TKingEngine.Modules.Input.Config;
using TKingEngine.Modules.Graphics.Config;

using TKingEngine.Root.Engine.Modules;

using EngineGraphicsConfig = TKingEngine.Internal.Graphics.Config.GraphicsConfig;
using EngineInputConfig    = TKingEngine.Internal.Input.Backend.Config.InputConfig;
using EngineWindowConfig   = TKingEngine.Internal.Window.Config.WindowConfig;


namespace TKingEngine.Root.Engine.Composition.Module;

/// <summary>Creates and registers the modules that make up one engine composition.</summary>
internal sealed class ModuleRegistration
{
    private readonly ILogger logger;

    public ModuleRegistration(ILogger logger)
        => this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

    public EngineModules Register(
        EngineOrchestrator orchestrator,
        string             projectRootPath
        )
    {
        ArgumentNullException.ThrowIfNull(orchestrator);

        var configuration = new ConfigModule(projectRootPath);
        var windowConfiguration = new WindowConfigurationService(
            logger,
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
            new TimeModule(logger),
            windowConfiguration,
            new WindowModule(
                logger,
                new SilkNetWindowSettings(),
                new EngineWindowConfig(),
                windowConfiguration),
            inputConfiguration,
            new InputModule(logger, new SilkNetInputSettings(), new EngineInputConfig(), inputConfiguration),
            new CursorModule(logger, new SilkNetCursorSettings()),
            new ShaderModule(logger),
            graphicsConfiguration,
            new GraphicsModule(logger, new VulkanSettings(), new EngineGraphicsConfig(), graphicsConfiguration),
            new AssetsModule(logger),
            new MeshModule(logger),
            new TextureModule(logger),
            new MaterialModule(logger),
            new CameraModule(logger),
            new RendererModule(logger),
            new ImGuiModule(logger));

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
        orchestrator.Register(modules.Renderer);
        orchestrator.Register(modules.ImGui);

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
    ImGuiModule                  ImGui
);
