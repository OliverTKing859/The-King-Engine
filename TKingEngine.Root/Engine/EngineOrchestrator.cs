using TKingEngine.Abstractions.Engine.Core.Game;
using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Core.Modules;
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
    ///                 Register runtime behaviors via <see cref="Abstractions.Engine.Core.Runtime.Cycle.IRuntimeModule"/>.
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
        private readonly ILogger            logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Orchestrator";

        // ═══ Module registry context (dependency container for modules)
        private readonly ModuleContext moduleContext;
        // ═══ Deterministic module execution order
        private readonly List<IModule> order = new();

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the engine orchestrator.
        /// </summary>
        /// <param name="logger">
        ///     Engine logger used for bootstrap and module lifecycle diagnostics.
        /// </param>
        public EngineOrchestrator(
            ILogger logger
            )
        {
            this.logger   = logger;

            moduleContext = new Core.Engine.Module.Context.ModuleContext(logger);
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
            RunWirePhase();
            RunValidatePhase();

            logger.Info(
                LogCategory,
                LogContext,
                "Module initialization complete"
            );

            return CreateEngine(game);  // ═══ "Activate" + "Runtime" come after "Window-Loaded"
        }

        // ════════════════════════════════════════════════════════════
        // MODULE REGISTRATION
        // ════════════════════════════════════════════════════════════
        private void RegisterModules()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Registering engine modules"
            );

            Add(new CoreModule(logger));
            Add(new WindowModule(logger));
            Add(new InputModule(logger));
            Add(new CursorModule(logger));
            Add(new RendererModule(logger));
            // ═══ Add(new PhysicsModule());
            // ═══ Add(new AudioModule());

            logger.Debug(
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
                core.Logger
            );

            var builder = new EngineLoopBuilder(loop.Lifecycle);

            Action? loadedHandler = null;

            loadedHandler = () =>
            {
                window.Manager.Loaded -= loadedHandler;

                logger.Info(
                    LogCategory,
                    LogContext,
                    "Window loaded → activating engine"
                );

                RunActivatePhase(
                    builder
                );

                logger.Info(
                    LogCategory,
                    LogContext,
                    "Window loaded → running runtime phase"
                );

                var registry = new RuntimeRegistry(builder);

                RunRuntimePhase(registry);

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
                core.Logger,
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
            moduleContext.Register(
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
            logger.Debug(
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
            logger.Debug(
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
            logger.Debug(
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
            logger.Debug(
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
        ///     <see cref="Abstractions.Engine.Core.Runtime.Cycle.IRuntimeModule.Runtime"/> on each that
        ///     participates in the runtime phase.
        /// </summary>
        /// <param name="registry">
        ///     The orchestrator-owned registry that routes registrations
        ///     to the engine loop infrastructure.
        /// </param>
        private void RunRuntimePhase(IRuntimeRegistry registry)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Running module runtime phase"
            );

            foreach (var module in order)
            {
                if (module is Abstractions.Engine.Core.Runtime.Cycle.IRuntimeModule runtimeable)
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
            logger.Debug(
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
