using TKingEngine.Abstractions.Engine.Core.Game;
using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Modules.Registry;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Core.Engine.Context;
using TKingEngine.Core.Engine.Loop;
using TKingEngine.Core.Engine.Module.Context;
using TKingEngine.Core.Engine.Runtime;
using TKingEngine.Core.Game.Context;

using TKingEngine.Root.Engine.Modules;

namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     Central composition root responsible for constructing,
    ///     wiring, validating, activating and disposing all engine modules.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="EngineOrchestrator"/> contains the engine's
    ///         high-level bootstrap pipeline and acts as the single place
    ///         with knowledge about module registration order and runtime composition.
    ///     </para>
    ///
    ///     <para>
    ///         The orchestrator executes the engine lifecycle in six ordered phases:
    ///     </para>
    ///
    ///     <list type="number">
    ///         <item><description>Register engine modules.</description></item>
    ///         <item><description>Build internal module resources.</description></item>
    ///         <item><description>Wire cross-module dependencies.</description></item>
    ///         <item><description>Validate runtime integrity.</description></item>
    ///         <item>
    ///             <description>
    ///                 Activate runtime resources after the window is loaded.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 Register runtime behaviors via <see cref="IModule"/>.
    ///             </description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         On engine shutdown, <see cref="IDisposableModule"/> implementations
    ///         are disposed in deterministic reverse registration order.
    ///     </para>
    ///
    ///     <para>
    ///         This class belongs to the engine bootstrap layer and executes
    ///         before the main runtime loop begins.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Root</c>.
    ///     </para>
    /// </remarks>
    public sealed class EngineOrchestrator
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Orchestrator";

        // ═══ Central Module resolution context
        private readonly IModuleContext  moduleContext;
        // ═══ Registry for Module initialization
        private readonly IModuleRegistry moduleRegistry;

        // ═══ RuntimeRegistry depends on EngineLoopBuilder (post-window), set in loadedHandler
        // ═══ before RunActivatePhase() so that RendererModule can forward it to VulkanOrchestrator
        private IRuntimeRegistry? runtimeRegistry;

        // ═══ Deterministic module execution order
        private readonly List<IModule> order = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="EngineOrchestrator"/> class
        ///     with the required logging, context, and registry infrastructure.
        /// </summary>
        /// <param name="logger">
        ///     The central logging service for diagnostic and runtime tracking.
        /// </param>
        /// <param name="moduleContext">
        ///     The central context repository used to resolve dependencies between components.
        /// </param>
        /// <param name="moduleRegistry">
        ///     The module registry responsible for managing early bootstrap registrations.
        /// </param>
        public EngineOrchestrator(
            ILogger logger
            )
        {
            this.logger = logger;

            moduleContext =
                new ModuleContext(
                    logger
                );

            moduleRegistry =
                new ModuleRegistry(
                    (ModuleContext)moduleContext
                );
        }

        // ════════════════════════════════════════════════════════════
        // ENTRY POINT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Builds and prepares a fully configured engine instance
        ///     for the provided game.
        /// </summary>
        /// <param name="game">
        ///     Game implementation that will be attached to the runtime.
        /// </param>
        /// <returns>
        ///     Fully configured <see cref="TKingEngine"/> instance.
        /// </returns>
        public TKingEngine Build(IGame game)
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Starting engine build pipeline"
            );

            // ═══ Centralized module registration order.
            // ═══ This is the only place with composition knowledge.
            RegisterModules();

            RunBuildPhase();

            logger.Info(
                LogCategory,
                LogContext,
                "Module build phase complete"
            );

            RunWirePhase();

            logger.Info(
                LogCategory,
                LogContext,
                "Module wire phase complete"
            );

            RunValidatePhase();

            logger.Info(
                LogCategory,
                LogContext,
                "Module validate phase complete"
            );

            return CreateEngine(game);  // ═══ "Activate" + "Runtime" come after "Window-Loaded"
        }

        // ════════════════════════════════════════════════════════════
        // MODULE REGISTRATION
        // ════════════════════════════════════════════════════════════
        private void RegisterModules()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Registering engine modules"
            );

            Add(new CoreModule(logger));
            Add(new WindowModule(logger));
            Add(new InputModule(logger));
            Add(new CursorModule(logger));
            Add(new RendererModule(
                logger,
                moduleRegistry,
                () => runtimeRegistry!
            ));

            // ═══ Add(new PhysicsModule());
            // ═══ Add(new AudioModule());

            logger.Info(
                LogCategory,
                LogContext,
                $"Registered {order.Count} modules"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ENGINE CREATION (Note the Silk.NET constraint)
        // ════════════════════════════════════════════════════════════
        private TKingEngine CreateEngine(IGame game)
        {
            var core   = moduleContext.Get<CoreModule>();
            var window = moduleContext.Get<WindowModule>();

            var engineContext = new EngineContext(
                core.EventBus,
                core.Time,
                core.Time,
                window.Manager
            );

            var loop = new EngineLoop(
                core.Time,
                engineContext,
                game,
                logger
            );

            var builder = new EngineLoopBuilder(loop.Lifecycle);

            Action? loadedHandler = null;

            loadedHandler = () =>
            {
                window.Manager.Loaded -= loadedHandler;


                RunActivatePhase(
                    builder
                );

                logger.Info(
                    LogCategory,
                    LogContext,
                    "Module activate phase complete"
                );

                var registry = new RuntimeRegistry(builder);

                RunRuntimePhase(registry);

                logger.Info(
                    LogCategory,
                    LogContext,
                    "Module runtime phase complete"
                );

                var gameContext = BuildGameContext(
                    game
                );

                logger.Info(
                    LogCategory,
                    LogContext,
                    "Initializing game"
                );

                game.Initialize(
                    gameContext
                );
            };

            window.Manager.Loaded  += loadedHandler;
            window.Manager.OnClose += RunDisposePhase;

            // ═══ Silk.NET requires GPU/runtime activation after window creation

            logger.Info(
                LogCategory,
                LogContext,
                "Engine ready"
            );

            return new TKingEngine(
                loop
            );
        }

        // ════════════════════════════════════════════════════════════
        // GAME CONTEXT (permitted exception for the IGame interface)
        // ════════════════════════════════════════════════════════════
        private GameContext BuildGameContext(
            IGame game
            )
        {
            var core   = moduleContext.Get<CoreModule>();
            var input  = moduleContext.Get<InputModule>();
            var cursor = moduleContext.Get<CursorModule>();

            return new GameContext(
                logger,
                input.QueryService,
                input.Registry,
                input.ContextManager,
                cursor.Manager,
                core.Time
            );
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers a module into the orchestrator registry
        ///     and preserves deterministic startup order.
        /// </summary>
        private void Add<TModule>(
            TModule module
            )
            where TModule : class, IModule
        {
            moduleRegistry.Register(
                module
            );

            order.Add(
                module
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUN LIFECYCLE PHASES
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD PHASE
        // ════════════════════════════════════════════════════════════
        private void RunBuildPhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module build phase"
            );

            foreach (var module in order)
            {
                if (module is IBuildableModule buildable)
                {
                    buildable.Build();
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // WIRE PHASE
        // ════════════════════════════════════════════════════════════
        private void RunWirePhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module wire phase"
            );

            foreach (var module in order)
            {
                if (module is IWireableModule wireable)
                {
                    wireable.Wire(moduleContext);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE PHASE
        // ════════════════════════════════════════════════════════════
        private void RunValidatePhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module validate phase"
            );

            foreach (var module in order)
            {
                if (module is IValidatableModule validatable)
                {
                    validatable.Validate();
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE PHASE
        // ════════════════════════════════════════════════════════════
        private void RunActivatePhase(IEngineLoopBuilder builder)
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module activate phase"
            );

            foreach (var module in order)
            {
                if (module is IActivateableModule activateable)
                {
                    activateable.Activate();
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Iterates all registered modules in forward order and invokes
        ///     <see cref="IRuntimeModule.Runtime"/> on each that
        ///     participates in the runtime phase.
        /// </summary>
        /// <param name="registry">
        ///     The orchestrator-owned registry that routes registrations
        ///     to the engine loop infrastructure.
        /// </param>
        private void RunRuntimePhase(IRuntimeRegistry registry)
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module runtime phase"
            );

            foreach (var module in order)
            {
                if (module is IRuntimeModule runtimeable)
                {
                    runtimeable.Runtime(registry);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Disposes all registered modules in REVERSE registration order.
        /// </summary>
        /// <remarks>
        ///     Only modules implementing <see cref="IDisposableModule"/> participate.
        ///     Disposal is deterministic and mirrors the inverse of the startup sequence.
        ///     Triggered automatically by <see cref="Core.Window.WindowManager.OnClose"/>.
        /// </remarks>
        private void RunDisposePhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module dispose phase (reverse order)"
            );

            for (int i = order.Count - 1; i >= 0; i--)
            {
                if (order[i] is IDisposableModule disposable)
                {
                    disposable.Dispose();
                }
            }

            logger.Info(
                LogCategory,
                LogContext,
                "Module dispose phase completed"
            );
        }
    }
}
