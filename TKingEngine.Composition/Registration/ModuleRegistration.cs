using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Core.Orchestrator;
using TKingEngine.Composition.Module.Dependency;
using TKingEngine.Internal.Assets;
using TKingEngine.Core.Module;
using TKingEngine.Internal.Mesh.Data;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Internal.Texture.Data;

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
using TKingEngine.Modules.Configuration;

using EngineGraphicsConfig = TKingEngine.Internal.Graphics.Config.GraphicsConfig;
using EngineInputConfig = TKingEngine.Internal.Input.Backend.Config.InputConfig;
using EngineWindowConfig = TKingEngine.Internal.Window.Config.WindowConfig;


namespace TKingEngine.Composition.Registration;

/// <summary>Creates and registers the modules that make up one engine composition.</summary>
internal sealed class ModuleRegistration
{
    private readonly ILogger                 _logger;
    private readonly ConfigurationRoots      _configRoots;
    private readonly ConfigurationProviderSelection _bootstrapConfig;
    private readonly GameConfig _gameConfig;

    public ModuleRegistration(
        ILogger                 logger,
        ConfigurationRoots      configRoots,
        ConfigurationProviderSelection bootstrapConfig,
        GameConfig gameConfig)
    {
        _logger          = logger          ?? throw new ArgumentNullException(nameof(logger));
        _configRoots     = configRoots     ?? throw new ArgumentNullException(nameof(configRoots));
        _bootstrapConfig = bootstrapConfig ?? throw new ArgumentNullException(nameof(bootstrapConfig));
        _gameConfig      = gameConfig      ?? throw new ArgumentNullException(nameof(gameConfig));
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
            new EngineWindowConfig { Title = _gameConfig.WindowTitle });
        var input = new InputModule(
            _logger,
            _bootstrapConfig.InputProvider,
            new EngineInputConfig());
        var cursor = new CursorModule(_logger, _bootstrapConfig.CursorProvider);
        var shader = new ShaderModule(_logger);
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

        IModule[] moduleGraph =
        [
            configuration, time, window, input, cursor, shader, graphics, assets,
            mesh, texture, material, camera, ui, renderer
        ];
        foreach (IModule module in new ModuleDependencyPlanner().Plan(moduleGraph))
            orchestrator.ModuleRegistry.Register(module);

        return modules;
    }
}

internal sealed record EngineModules(
    ConfigModule Configuration,
    TimeModule Time,
    WindowModule Window,
    WindowModule WindowConfiguration,
    InputModule Input,
    CursorModule Cursor,
    ShaderModule Shader,
    GraphicsModule Graphics,
    AssetsModule Assets,
    MeshModule Mesh,
    TextureModule Texture,
    MaterialModule Material,
    CameraModule Camera,
    RendererModule Renderer,
    UIModule UI
);
