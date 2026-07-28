using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Abstractions.Game;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Registry.Runtime;

using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game.Context;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Core.Time;

using TKingEngine.Infrastructure.Cursor.Backend;
using TKingEngine.Infrastructure.Graphics.Backend;
using TKingEngine.Infrastructure.Input.Backend;
using TKingEngine.Infrastructure.Windowing.Backend;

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
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IGameApplication"/>
    ///         <seealso cref="EngineOrchestrator"/>
    ///         <seealso cref="EngineContext"/>
    ///         <seealso cref="EngineLoop"/>
    ///     </para>
    /// </remarks>
    public sealed class EngineBootstrap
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

        /// <summary>⌛ <i>Engine time manager for dynamics and delta updates.</i></summary>
        private readonly EngineTimeManager timeManager;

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
            ILogger logger
            )
        {
            this.logger = logger;

            eventBus    = new EngineEventBus();
            timeManager = new EngineTimeManager();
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
        ///         <see cref="IGameApplication"/> through <c>LoadServices</c>.
        ///         If the game implementation supports lifecycle contracts
        ///         (<see cref="IInitializable"/>, <see cref="IPreTickable"/>,
        ///         <see cref="ITickable"/>, <see cref="IFixedTickable"/>,
        ///         <see cref="IPostTickable"/>, <see cref="IRenderable"/>),
        ///         it is registered into the runtime lifecycle dispatcher.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        /// <param name="game">🎮 <i>Game specification supplying custom runtime initialization.</i></param>
        /// <returns>🧱 <i>A configured, runnable engine wrapper instance.</i></returns>
        public TKingEngine Build(IGameApplication game)
        {
            // ════════════════════════════════════════════════════════════════════════════════
            // COMPOSITION LAYER
            // ════════════════════════════════════════════════════════════════════════════════
            var orchestrator =
                EngineOrchestrator.Create(
                    logger
                );

            // ════════════════════════════════════════════════════════════════════════════════
            // MODULE REGISTRATION
            // ════════════════════════════════════════════════════════════════════════════════
            orchestrator.Register(
                new WindowModule(
                    logger
                )
            );

            orchestrator.Register(
                new InputModule(
                    logger
                )
            );

            orchestrator.Register(
                new CursorModule(
                    logger
                )
            );

            orchestrator.Register(
                new RendererModule(
                    logger,
                    eventBus,
                    timeManager,
                    timeManager,
                    timeManager
                )
            );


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
            orchestrator.ServiceRegistry.Register<IWindowBackendServices>(
                new WindowBackendServices()
            );

            orchestrator.ServiceRegistry.Register<IInputBackendServices>(
                new InputBackendServices()
            );

            orchestrator.ServiceRegistry.Register<ICursorBackendServices>(
                new CursorBackendServices()
            );

            orchestrator.ServiceRegistry.Register<IRendererBackendServices>(
                new RendererBackendServices()
            );

            // ════════════════════════════════════════════════════════════════════════════════

            orchestrator.RunWirePhase();

            orchestrator.RunValidatePhase();

            // ════════════════════════════════════════════════════════════════════════════════
            // ENGINE CONTEXT
            // ════════════════════════════════════════════════════════════════════════════════
            var moduleContext = orchestrator.Context;

            var window =
                moduleContext.Get<WindowModule>();

            // ════════════════════════════════════════════════════════════════════════════════
            // ENGINE CONTEXT + LOOP INITIALIZATION
            // ════════════════════════════════════════════════════════════════════════════════
            var engineContext =
                new EngineContext(
                    eventBus,
                    timeManager,
                    timeManager,
                    timeManager
            );

            var loop =
                new EngineLoop(
                    engineContext,
                    timeManager,
                    window.Facade,
                    game,
                    logger
            );

            var registry =
                new EngineLoopRegistry(
                    loop.Lifecycle
            );

            // ════════════════════════════════════════════════════════════════════════════════
            // WINDOW LOADED HOOK -> RUNTIME ACTIVATION
            // ════════════════════════════════════════════════════════════════════════════════
            Action? loadedHandler = null;

            loadedHandler = () =>
            {
                // ═══ Ensure one-time execution
                window.Facade.Loaded -= loadedHandler;

                // ═══ Activate runtime-bound modules
                orchestrator.RunActivatePhase();

                // ═══ Create runtime registry after loop is available
                var runtimeRegistry =
                    new RuntimeRegistry(registry);

                // ═══ Execute runtime phase for all runtime-capable modules
                orchestrator.RunRuntimePhase(runtimeRegistry);

                logger.Info(
                    LogCategory,
                    LogContext,
                    "Initializing game"
                );

                // ═══ Initialize game with fully resolved engine context
                game.LoadServices(BuildGameContext(
                    game,
                    moduleContext
                    )
                );

                if (game is IInitializable initializable)
                    runtimeRegistry.RegisterInitializable(initializable);

                if (game is IPreTickable preTickable)
                    runtimeRegistry.RegisterPreUpdate(preTickable);

                if (game is ITickable tickable)
                    runtimeRegistry.RegisterUpdate(tickable);

                if (game is IFixedTickable fixedTickable)
                    runtimeRegistry.RegisterFixedUpdate(fixedTickable);

                if (game is IPostTickable postTickable)
                    runtimeRegistry.RegisterPostUpdate(postTickable);

                if (game is IRenderable renderable)
                    runtimeRegistry.RegisterRender(renderable);
            };

            window.Facade.Loaded  += loadedHandler;
            window.Facade.OnClose += orchestrator.RunDisposePhase;

            return new TKingEngine(
                loop
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GAME CONTEXT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Construct the client-facing game initialization context from resolved module backends.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This method gathers core module states, such as input and cursors, and packs them
        ///         into a structured layout to easily expose essential engine components.
        ///     </para>
        /// </remarks>
        /// <param name="game">🎮 <i>Game client requiring startup context.</i></param>
        /// <param name="moduleContext">🧩 <i>Internal module resolution context containing registered singletons.</i></param>
        /// <returns>🧷 <i>State and service routing container with active framework handles.</i></returns>
        private GameServices BuildGameContext(
            IGameApplication          game,
            IModuleContext moduleContext
            )
        {
            var input =
                moduleContext.Get<InputModule>();

            var cursor =
                moduleContext.Get<CursorModule>();

            // WIP: Renderer context integration
            // var renderer =
            //    moduleContext.Get<RendererModule>();

            return new GameServices(
                logger,
                input.Input,
                cursor.Cursor,
                timeManager
            );
        }
    }
}
