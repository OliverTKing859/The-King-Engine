using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Window.Config;

using TKingEngine.Composition.Module.Dependency;

using TKingEngine.Core.Module;
using TKingEngine.Core.Runtime.Contracts;
using TKingEngine.Core.Services;

using TKingEngine.Modules.Assets;
using TKingEngine.Modules.Assets.Contracts;
using TKingEngine.Modules.Camera;
using TKingEngine.Modules.Camera.Contracts;
using TKingEngine.Modules.Configuration;
using TKingEngine.Modules.Configuration.Contracts;
using TKingEngine.Modules.Cursor;
using TKingEngine.Modules.Cursor.Contracts;
using TKingEngine.Modules.Graphics;
using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Input;
using TKingEngine.Modules.Input.Contracts;
using TKingEngine.Modules.Material;
using TKingEngine.Modules.Material.Contracts;
using TKingEngine.Modules.Mesh;
using TKingEngine.Modules.Mesh.Contracts;
using TKingEngine.Modules.Renderer;
using TKingEngine.Modules.Renderer.Contracts;
using TKingEngine.Modules.Shader;
using TKingEngine.Modules.Shader.Contracts;
using TKingEngine.Modules.Texture;
using TKingEngine.Modules.Texture.Contracts;
using TKingEngine.Modules.Time;
using TKingEngine.Modules.Time.Contracts;
using TKingEngine.Modules.UserInterface;
using TKingEngine.Modules.UserInterface.Contracts;
using TKingEngine.Modules.Window;
using TKingEngine.Modules.Window.Contracts;

using EngineGraphicsConfig = TKingEngine.Internal.Graphics.Config.GraphicsConfig;
using EngineInputConfig = TKingEngine.Internal.Input.Backend.Config.InputConfig;

namespace TKingEngine.Composition.Registration;

/// <summary>Creates and registers the modules that make up one engine composition.</summary>
/// <remarks>
/// Modules are instantiated exclusively through their provider-owned creation entries and
/// consumed via public contracts. Concrete module implementations remain internal; no
/// <c>InternalsVisibleTo</c> is required. Composition owns registration order only.
/// </remarks>
internal sealed class ModuleRegistration
{
    private readonly ILogger                        _logger;
    private readonly ConfigurationRoots             _configRoots;
    private readonly ConfigurationProviderSelection _bootstrapConfig;
    private readonly GameConfig                     _gameConfig;

    public ModuleRegistration(
        ILogger                        logger,
        ConfigurationRoots             configRoots,
        ConfigurationProviderSelection bootstrapConfig,
        GameConfig                     gameConfig
        )
    {
        _logger          = logger          ?? throw new ArgumentNullException(nameof(logger));
        _configRoots     = configRoots     ?? throw new ArgumentNullException(nameof(configRoots));
        _bootstrapConfig = bootstrapConfig ?? throw new ArgumentNullException(nameof(bootstrapConfig));
        _gameConfig      = gameConfig      ?? throw new ArgumentNullException(nameof(gameConfig));
    }

    public EngineModules Register(IEngineOrchestratorContract orchestrator)
    {
        ArgumentNullException.ThrowIfNull(orchestrator);

        IModule configuration = ConfigModuleEntry.Create(_configRoots, _logger);
        IModule time = TimeModuleEntry.Create(_logger);
        IModule window = WindowModuleEntry.Create(
            _logger,
            _bootstrapConfig.WindowProvider,
            new EngineWindowConfig { Title = _gameConfig.WindowTitle }
            );
        IModule input = InputModuleEntry.Create(
            _logger,
            _bootstrapConfig.InputProvider,
            new EngineInputConfig()
            );
        IModule cursor = CursorModuleEntry.Create(_logger, _bootstrapConfig.CursorProvider);
        IModule shader = ShaderModuleEntry.Create(_logger);
        IModule graphics = GraphicsModuleEntry.Create(
            _logger,
            _bootstrapConfig.GraphicsGpuApi,
            new EngineGraphicsConfig()
            );
        IModule assets = AssetsModuleEntry.Create(_logger);
        IModule mesh = MeshModuleEntry.Create(_logger);
        IModule texture = TextureModuleEntry.Create(_logger);
        IModule material = MaterialModuleEntry.Create(_logger);
        IModule camera = CameraModuleEntry.Create(_logger);
        IModule renderer = RendererModuleEntry.Create(_logger);
        IModule ui = UIModuleEntry.Create(_logger);

        var modules = new EngineModules(
            (IConfigurationContracts)configuration,
            (ITimeContract)time,
            (IWindowPlatformContract)window,
            (IWindowConfigurationContract)window,
            (IInputPlatformContract)input,
            (ICursorContract)cursor,
            (IShaderContract)shader,
            (IGraphicsPlatformContract)graphics,
            (IAssetsContract)assets,
            (IMeshContract)mesh,
            (ITextureContract)texture,
            (IMaterialContract)material,
            (ICameraContract)camera,
            (IRendererContract)renderer,
            (IUIContract)ui
            );

        IModule[] moduleGraph =
        [
            configuration, time, window, input, cursor, shader, graphics, assets,
            mesh, texture, material, camera, ui, renderer
        ];
        foreach (IModule module in new ModuleDependencyPlanner().Plan(moduleGraph))
            orchestrator.ModuleRegistry.Register(module);

        // A3: each module registers its own backend services; Composition only invokes
        // the owner-side contract and never references backend implementations directly.
        foreach (IModule module in moduleGraph)
            if (module is IBackendServiceRegistrar registrar)
                registrar.RegisterBackendServices(orchestrator.ServiceRegistry);

        return modules;
    }
}

internal sealed record EngineModules(
    IConfigurationContracts      Configuration,
    ITimeContract                Time,
    IWindowPlatformContract      Window,
    IWindowConfigurationContract WindowConfiguration,
    IInputPlatformContract       Input,
    ICursorContract              Cursor,
    IShaderContract              Shader,
    IGraphicsPlatformContract    Graphics,
    IAssetsContract              Assets,
    IMeshContract                Mesh,
    ITextureContract             Texture,
    IMaterialContract            Material,
    ICameraContract              Camera,
    IRendererContract            Renderer,
    IUIContract                  UI
    );