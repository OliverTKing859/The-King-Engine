using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Core.Game;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Registry.Runtime;

using TKingEngine.Core.Context;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game.Context;
using TKingEngine.Core.Time;
using TKingEngine.Core.Orchestrator;

using TKingEngine.Root.Engine.Modules;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Infrastructure.Graphics;


namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     Root composition entry point of the engine.
    ///     
    ///     <para>
    ///         The bootstrap is responsible for constructing the entire engine
    ///         composition graph, wiring all concrete modules, and binding the
    ///         engine lifecycle to the underlying window and runtime systems.
    ///     </para>
    ///     
    ///     <para>
    ///         It acts as the single entry point that connects engine core,
    ///         module system, and game layer into a runnable runtime instance.
    ///     </para>
    /// </summary>
    /// <remarks>
    ///     Responsibilities:
    ///     
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Instantiate all concrete engine modules</description>
    ///         </item>
    ///         <item>
    ///             <description>Register modules into the EngineOrchestrator</description>
    ///         </item>
    ///         <item>
    ///             <description>Create engine loop and engine context</description>
    ///         </item>
    ///         <item>
    ///             <description>Bind lifecycle events (window loaded / close)</description>
    ///         </item>
    ///         <item>
    ///             <description>Initialize the game entry point</description>
    ///         </item>
    ///     </list>
    ///     
    ///     <para>
    ///         Non-responsibilities:
    ///     </para>
    ///     
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Execution of lifecycle phases (handled by orchestrator)</description>
    ///         </item>
    ///         <item>
    ///             <description>Implementation of module logic</description>
    ///         </item>
    ///         <item>
    ///             <description>Runtime frame execution logic</description>
    ///         </item>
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
        // ═══ Engine Time
        private readonly TimeManager time;

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="EngineBootstrap"/> class.
        /// </summary>
        /// <param name="logger">
        ///     Engine-wide logger used for composition and lifecycle diagnostics.
        /// </param>
        public EngineBootstrap(
            ILogger logger
            )
        {
            this.logger = logger;

            eventBus  = new EventBus();
            time      = new TimeManager();
        }

        // ════════════════════════════════════════════════════════════
        // BUILD PIPELINE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Builds the full engine instance using the provided game implementation.
        ///     
        ///     <para>
        ///         This method constructs the entire engine composition graph,
        ///         executes early lifecycle phases, and binds runtime execution
        ///         to the window system before returning a runnable engine instance.
        ///     </para>
        /// </summary>
        /// <param name="game">
        ///     Game implementation providing application-specific logic and initialization.
        /// </param>
        /// <returns>
        ///     Fully initialized <see cref="TKingEngine"/> instance ready for execution.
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
            // CONCRETE MODULE CREATION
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
                    eventBus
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
            orchestrator.RunWirePhase();
            orchestrator.RunValidatePhase();

            // ════════════════════════════════════════════════════════════
            // SERVICES
            // ════════════════════════════════════════════════════════════
            orchestrator.ServiceRegistry.Register<IRendererBackendServices>(
                new RendererBackendServices()
            );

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
                    time,
                    time
                );

            var loop =
                new EngineLoop(
                    time,
                    engineContext,
                    window.Manager,
                    game,
                    logger
                );

            var builder =
                new EngineLoopBuilder(
                    loop.Lifecycle
                );


            // ════════════════════════════════════════════════════════════
            // WINDOW LOADED HOOK -> RUNTIME ACTIVATION
            // ════════════════════════════════════════════════════════════

            Action? loadedHandler = null;

            loadedHandler = () =>
            {
                // ═══ Unsubscribe immediately to ensure one-time execution
                window.Manager.Loaded -= loadedHandler;

                // ═══ Activate modules that require runtime loop binding
                orchestrator.RunActivatePhase(builder);


                // ═══ Create runtime registry after loop builder is available
                var runtimeRegistry =
                    new RuntimeRegistry(builder);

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

            window.Manager.Loaded  += loadedHandler;
            window.Manager.OnClose += orchestrator.RunDisposePhase;

            return new TKingEngine(
                loop
            );
        }

        // ════════════════════════════════════════════════════════════
        // GAME CONTEXT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Builds the runtime game context by resolving required engine
        ///     modules and injecting their exposed services into a unified
        ///     game-facing API.
        /// </summary>
        /// <param name="game">
        ///     Game instance requesting initialization context.
        /// </param>
        /// <param name="moduleContext">
        ///     Shared module context containing all resolved engine modules.
        /// </param>
        /// <returns>
        ///     Fully constructed <see cref="GameContext"/> used by the game layer.
        /// </returns>
        private GameContext BuildGameContext(
            IGame          game,
            IModuleContext moduleContext
            )
        {
            var input =
                moduleContext.Get<InputModule>();

            var cursor =
                moduleContext.Get<CursorModule>();

            // WIP
            // var renderer =
            //    moduleContext.Get<RendererModule>();

            return new GameContext(
                logger,
                input.QueryService,
                input.Registry,
                input.ContextManager,
                cursor.Manager,
                time
            );
        }
    }
}
