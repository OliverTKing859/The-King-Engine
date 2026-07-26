using TKingEngine.Abstractions.Core.Event;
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
    ///     ⚙️ Root composition entry point of the engine.
    ///     
    ///     <para>
    ///         Responsible for constructing the full engine composition graph,
    ///         wiring all modules, and binding lifecycle execution to the
    ///         underlying window system.
    ///     </para>
    ///     
    ///     <para>
    ///         Acts as the single bootstrap layer connecting:
    ///         engine core, module system, and game layer.
    ///     </para>
    /// </summary>
    /// <remarks>
    ///     Responsibilities:
    ///     
    ///     <list type="bullet">
    ///         <item><description>Instantiate all engine modules</description></item>
    ///         <item><description>Register modules in the orchestrator</description></item>
    ///         <item><description>Execute pre-runtime lifecycle phases</description></item>
    ///         <item><description>Bind window lifecycle events</description></item>
    ///         <item><description>Initialize game entry point</description></item>
    ///     </list>
    ///     
    ///     Non-responsibilities:
    ///     
    ///     <list type="bullet">
    ///         <item><description>Module implementation logic</description></item>
    ///         <item><description>Runtime frame execution</description></item>
    ///         <item><description>Lifecycle phase orchestration (handled by orchestrator)</description></item>
    ///     </list>
    /// </remarks>
    public sealed class EngineBootstrap
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Bootstrap";
        
        // ═══ Engine EventBus
        private readonly IEventBus   eventBus;

        // ═══ Engine Time System
        private readonly EngineTimeManager timeManager;

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="EngineBootstrap"/> class.
        /// </summary>
        /// <param name="logger">
        ///     Engine-wide logger used for bootstrap diagnostics and lifecycle tracing.
        /// </param>
        public EngineBootstrap(
            ILogger logger
            )
        {
            this.logger = logger;

            eventBus    = new EngineEventBus();
            timeManager = new EngineTimeManager();
        }

        // ════════════════════════════════════════════════════════════
        // BUILD PIPELINE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Builds a fully initialized engine instance from a game implementation.
        ///     
        ///     <para>
        ///         This method constructs the entire composition graph, executes
        ///         early lifecycle phases, and binds runtime execution to the
        ///         window system.
        ///     </para>
        /// </summary>
        /// <param name="game">
        ///     Game implementation providing application-specific logic.
        /// </param>
        /// <returns>
        ///     Fully initialized engine instance ready for execution.
        /// </returns>
        public TKingEngine Build(IGame game)
        {
            // ════════════════════════════════════════════════════════════
            // COMPOSITION LAYER
            // ════════════════════════════════════════════════════════════
            var orchestrator =
                EngineOrchestrator.Create(
                    logger
                );

            // ════════════════════════════════════════════════════════════
            // MODULE REGISTRATION
            // ════════════════════════════════════════════════════════════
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

            // ════════════════════════════════════════════════════════════
            // LIFECYCLE PHASE (PRE-RUNTIME)
            // ════════════════════════════════════════════════════════════
            orchestrator.RunBuildPhase();

            orchestrator.RunConfigPhase();

            // ════════════════════════════════════════════════════════════
            // SERVICES
            // ════════════════════════════════════════════════════════════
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

            // ════════════════════════════════════════════════════════════

            orchestrator.RunWirePhase();

            orchestrator.RunValidatePhase();

            // ════════════════════════════════════════════════════════════
            // ENGINE CONTEXT
            // ════════════════════════════════════════════════════════════
            var moduleContext = orchestrator.Context;

            var window =
                moduleContext.Get<WindowModule>();

            // ════════════════════════════════════════════════════════════
            // ENGINE CONTEXT + LOOP INITIALIZATION
            // ════════════════════════════════════════════════════════════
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

            // ════════════════════════════════════════════════════════════
            // WINDOW LOADED HOOK -> RUNTIME ACTIVATION
            // ════════════════════════════════════════════════════════════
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
                game.Initialize(
                    BuildGameContext(
                        game,
                        moduleContext
                    )
                );
            };

            window.Facade.Loaded  += loadedHandler;
            window.Facade.OnClose += orchestrator.RunDisposePhase;

            return new TKingEngine(
                loop
            );
        }

        // ════════════════════════════════════════════════════════════
        // GAME CONTEXT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Builds the runtime game context from resolved engine modules.
        /// </summary>
        /// <param name="game">Game instance requesting initialization context.</param>
        /// <param name="moduleContext">Engine module context.</param>
        /// <returns>Fully constructed game-facing runtime context.</returns>
        private GameServices BuildGameContext(
            IGame          game,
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
