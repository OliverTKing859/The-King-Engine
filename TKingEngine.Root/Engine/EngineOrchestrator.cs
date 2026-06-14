using TKingEngine.Abstractions.Engine.Core.Features;
using TKingEngine.Abstractions.Engine.Core.Game;
using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Core.Runtime;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Core.Engine;
using TKingEngine.Core.Engine.Context;
using TKingEngine.Core.Engine.Loop;
using TKingEngine.Core.Game.Context;
using TKingEngine.Root.Engine.Modules;

namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     Central composition root responsible for constructing,
    ///     wiring, validating, and activating all engine modules.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="EngineOrchestrator"/> contains the engine's
    ///         high-level bootstrap pipeline and acts as the single place
    ///         with knowledge about module registration order and runtime composition.
    ///     </para>
    ///     
    ///     <para>
    ///         The orchestrator executes the engine startup lifecycle in multiple phases:
    ///     </para>
    ///     
    ///     <list type="number">
    ///         <item>
    ///             <description>
    ///                 Register engine modules.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 Build internal module resources.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 Wire cross-module dependencies.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 Validate runtime integrity.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 Activate runtime systems after the window is fully loaded.
    ///             </description>
    ///         </item>
    ///     </list>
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
        private readonly EngineModuleContext moduleContext;
        // ═══ Deterministic module execution order
        private readonly List<IEngineFeatures> order = new();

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
            this.logger = logger;

            moduleContext     = new EngineModuleContext(logger);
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

            return CreateEngine(game);  // ═══ “Activate” comes after “Window-Loaded”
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
            // ═══ Add(new RendererModule());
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
                    "Creating game context"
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

            window.Manager.Loaded += loadedHandler;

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
            where TModule : class, IEngineFeatures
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
                    activateable.Activate(builder);
                }
            }
        }
    }
}
