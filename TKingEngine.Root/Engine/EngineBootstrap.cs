using TKingEngine.API.Core.Game;
using TKingEngine.API.Core.Event;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Modules.Composition;

using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Loop.Registry;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Graphics.Backend.Services;
using TKingEngine.Infrastructure.Cursor.Backend.Services;
using TKingEngine.Infrastructure.Input.Backend.Services;
using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Infrastructure.Window.Backend.Services;
using TKingEngine.Internal.Cursor.Backend;

using TKingEngine.Root.Engine.Config;
using TKingEngine.Root.Engine.Game;
using TKingEngine.Root.Engine.Modules;


namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     🚀 <b>Root composition entry point</b> of the engine responsible for constructing
    ///     the full module composition graph and wiring lifecycle execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The bootstrap class serves as the initial coordination routine that executes at startup.
    ///         It compiles all necessary modules, hooks up cross-cutting concerns, and transfers
    ///         execution over to the update loop.
    ///     </para>
    ///
    ///     <para>
    ///         <b>Core Responsibilities:</b>
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🏗️ <i>Instantiates and registers engine modules in the orchestrator.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🔌 <i>Wires inter-module backend services and contexts.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🩷 <i>Coordinates sequential pre-runtime lifecycle phases (Build, Config, Wire, Validate).</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🪟 <i>Binds window lifecycle callbacks to operational loops and disposal events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎮 <i>Powers application-specific initialization on load.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         <b>Non-Responsibilities:</b>
    ///         <list type="bullet">
    ///             <item>
    ///                 <description><i>Defining specific module behaviors or direct component loops.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description><i>Managing active frame ticking or performance measurement during runtime.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
        ///         <seealso cref="IGame"/>
    ///         <seealso cref="EngineOrchestrator"/>
    ///         <seealso cref="EngineContext"/>
    ///         <seealso cref="EngineLoop"/>
    ///     </para>
    /// </remarks>
    internal sealed class EngineBootstrap
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger for bootstrap diagnostics and lifecycle tracing.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📑 <i>Logging category for root orchestration.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying bootstrap operations.</i></summary>
        private static readonly string      LogContext  = "Bootstrap";

        /// <summary>🎆 <i>Engine event bus for inter-system decoupling.</i></summary>
        private readonly IEventBus   eventBus;

        /// <summary>
        ///     ⚙️ <i>Engine configuration object supplying backend selection and subsystem
        ///     settings to each module during construction.</i>
        /// </summary>
        private readonly EngineConfig config;
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineBootstrap"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This sets up the basic event distribution systems and timeline managers
        ///         before the full infrastructure modules are registered.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Engine-wide logging provider for bootstrap tracking.</i></param>
        public EngineBootstrap(
            ILogger      logger,
            EngineConfig config)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(config);

            this.logger = logger;
            this.config = config;

            eventBus    = new EventBus();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds and wires a fully initialized engine instance from the defined game logic.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This routing function constructs the entire service ecosystem by registering module singletons,
        ///         running prerequisite build/config routines, registering system backends, and attaching loaded/closed
        ///         listeners to the window lifetime loop.
        ///     </para>
        ///     <para>
        ///         After engine modules are activated, the game entry point receives its resolved
        ///         <see cref="IGame"/> through <see cref="IGame.Initialize"/>.
        ///         The public game update methods are adapted to the internal tick
        ///         lifecycle without exposing those lifecycle contracts to the game.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        /// <param name="game">🎮 <i>Game specification supplying custom runtime initialization.</i></param>
        /// <returns>🧱 <i>A configured, runnable engine wrapper instance.</i></returns>
        public TKingEngine Build(IGame game)
            => Build(game, new GameInstanceId(1), new GameConfig());

        internal TKingEngine Build(
            IGame game,
            GameInstanceId gameInstanceId,
            GameConfig gameConfig)
        {
            var composition = ModuleCompositionResolver.Resolve(gameConfig.Requirements);

            // ════════════════════════════════════════════════════════════════════════════════
            // COMPOSITION LAYER
            // ════════════════════════════════════════════════════════════════════════════════
            var orchestrator = EngineOrchestrator.Create(logger);

            // ════════════════════════════════════════════════════════════════════════════════
            // MODULE REGISTRATION
            // ════════════════════════════════════════════════════════════════════════════════
            foreach (var capability in composition.Capabilities)
            {
                switch (capability)
                {
                    case GameCapability.Window:
                        orchestrator.Register(new WindowModule(
                            logger,
                            config.WindowSettings,
                            config.WindowConfig,
                            config.GraphicsSettings,
                            config.GraphicsConfig
                        ));
                        break;
                    case GameCapability.Input:
                        orchestrator.Register(new InputModule(logger, config.InputSettings, config.InputConfig));
                        break;
                    case GameCapability.Cursor:
                        orchestrator.Register(new CursorModule(logger, config.CursorSettings));
                        break;
                    case GameCapability.Camera:
                        orchestrator.Register(new CameraModule(logger));
                        break;
                    case GameCapability.Time:
                        orchestrator.Register(new TimeModule(logger));
                        break;
                    case GameCapability.Graphics:
                        orchestrator.Register(new GraphicsModule(logger, config.GraphicsSettings, config.GraphicsConfig));
                        break;
                    case GameCapability.Shader:
                        orchestrator.Register(new ShaderModule(logger));
                        break;
                    case GameCapability.Assets:
                        orchestrator.Register(new AssetsModule(logger));
                        break;
                    case GameCapability.Mesh:
                        orchestrator.Register(new MeshModule(logger));
                        break;
                    case GameCapability.Texture:
                        orchestrator.Register(new TextureModule(logger));
                        break;
                    case GameCapability.Material:
                        orchestrator.Register(new MaterialModule(logger));
                        break;
                    case GameCapability.Renderer:
                        orchestrator.Register(new RendererModule(logger));
                        break;
                    case GameCapability.World:
                        // World has no current Root module; retain it as a composition capability.
                        break;
                }
            }

            logger.Info(
                LogCategory,
                LogContext,
                $"Engine composition completed. Registered {orchestrator.ModuleCount} modules."
            );

            // ════════════════════════════════════════════════════════════════════════════════
            // LIFECYCLE PHASE (PRE-RUNTIME)
            // ════════════════════════════════════════════════════════════════════════════════
            orchestrator.RunBuildPhase();

            orchestrator.RunConfigPhase();

            // ════════════════════════════════════════════════════════════════════════════════
            // SERVICES
            // ════════════════════════════════════════════════════════════════════════════════
            if (composition.Requires(GameCapability.Window))
                orchestrator.ServiceRegistry.Register<IWindowBackendServices>(new WindowBackendServices());

            if (composition.Requires(GameCapability.Input))
                orchestrator.ServiceRegistry.Register<IInputBackendServices>(new InputBackendServices());

            if (composition.Requires(GameCapability.Texture))
                orchestrator.ServiceRegistry.Register<IImageBackendServices>(new ImageBackendServices());

            if (composition.Requires(GameCapability.Cursor))
                orchestrator.ServiceRegistry.Register<ICursorBackendServices>(new CursorBackendServices());

            if (composition.Requires(GameCapability.Graphics))
                orchestrator.ServiceRegistry.Register<IGraphicsBackendServices>(new GraphicsBackendServices());
            // ════════════════════════════════════════════════════════════════════════════════

            orchestrator.RunWirePhase();

            orchestrator.RunValidatePhase();

            // ════════════════════════════════════════════════════════════════════════════════
            // ENGINE CONTEXT
            // ════════════════════════════════════════════════════════════════════════════════
            var moduleContext = orchestrator.Context;

            moduleContext.TryGet<WindowModule>(out var windowModule);
            var legacyWindow = windowModule is null
                ? null
                : windowModule.Registry.Get(windowModule.LegacyWindowId);
            var time = moduleContext.Get<TimeModule>();

            // ════════════════════════════════════════════════════════════════════════════════
            // ENGINE CONTEXT + LOOP INITIALIZATION
            // ════════════════════════════════════════════════════════════════════════════════
            var engineContext = new EngineContext(
                eventBus,
                time.Manager,
                time.Manager,
                time.Manager
            );

            var loop = new EngineLoop(
                engineContext,
                time.Manager,
                legacyWindow?.Window,
                logger
            );

            var registry = new EngineLoopRegistry(loop.Lifecycle);

            // ════════════════════════════════════════════════════════════════════════════════
            // WINDOW LOADED HOOK -> RUNTIME ACTIVATION
            // ════════════════════════════════════════════════════════════════════════════════
            Action initializeRuntime = () =>
            {
                // ═══ Activate runtime-bound modules
                orchestrator.RunActivatePhase();

                // ═══ Create runtime registry after loop is available
                var runtimeRegistry = new RuntimeRegistry(registry);

                logger.Info(
                    LogCategory,
                    LogContext,
                    "Initializing game"
                );

                moduleContext.TryGet<InputModule>(out var input);
                moduleContext.TryGet<CursorModule>(out var cursor);
                moduleContext.TryGet<CameraModule>(out var camera);
                moduleContext.TryGet<AssetsModule>(out var assets);
                moduleContext.TryGet<MeshModule>(out var mesh);
                moduleContext.TryGet<TextureModule>(out var texture);
                moduleContext.TryGet<ShaderModule>(out var shader);
                moduleContext.TryGet<MaterialModule>(out var material);
                moduleContext.TryGet<RendererModule>(out var renderer);

                // ═══ Initialize the public game contract after module activation.
                var gameAdapter = new GameLifecycleAdapter(
                    game,
                    new GameContext(
                        gameInstanceId,
                        logger,
                        time.Time,
                        input?.Input,
                        cursor?.Cursor,
                        legacyWindow?.Window,
                        camera?.Camera,
                        assets?.Assets,
                        mesh?.Facade,
                        texture?.Facade,
                        shader?.Shader,
                        material?.Facade,
                        renderer?.Renderer
                    )
                );

                if (game is IGameConfigurable configurable)
                    configurable.Configure(gameConfig);

                gameAdapter.Initialize();

                // ═══ Register module runtime systems after game initialization.
                orchestrator.RunRuntimePhase(runtimeRegistry);

                runtimeRegistry.RegisterUpdate(gameAdapter);
                runtimeRegistry.RegisterFixedUpdate(gameAdapter);
            };

            if (legacyWindow is not null)
            {
                Action? loadedHandler = null;
                loadedHandler = () =>
                {
                    legacyWindow.Facade.Loaded -= loadedHandler;
                    initializeRuntime();
                };

                legacyWindow.Facade.Loaded += loadedHandler;
            }
            else
            {
                initializeRuntime();
            }

            return new TKingEngine(loop, logger, config, game, gameConfig, gameInstanceId);
        }

        // ════════════════════════════════════════════════════════════════════════════════
    }
}
