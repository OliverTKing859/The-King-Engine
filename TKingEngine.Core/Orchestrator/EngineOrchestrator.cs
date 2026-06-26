using TKingEngine.Abstractions.Core.Loop;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Module;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Registry.Services;
using TKingEngine.Composition.Services;

namespace TKingEngine.Core.Orchestrator
{
    /// <summary>
    ///     Central orchestration root of the engine responsible for managing
    ///     the full module lifecycle from construction and registration through
    ///     validation, activation, runtime execution, and disposal.
    ///     
    ///     <para>
    ///         The orchestrator guarantees deterministic execution order and
    ///         provides a single composition entry point for all engine modules.
    ///     </para>
    /// </summary>
    public sealed class EngineOrchestrator
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Core;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Orchestrator";

        // ═══ Central Module resolution context
        private readonly IModuleContext  moduleContext;
        // ═══ Registry for Module initialization
        private readonly IModuleRegistry moduleRegistry;

        // ═══ Central Module resolution Services
        private readonly IModuleServices moduleServices;
        // ═══ Registry for Module initialization
        private readonly IModuleServiceRegistry moduleServiceRegistry;

        // ═══ Deterministic module execution order
        private readonly List<IModule> order = new();

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Provides access to the shared module context used across all
        ///     engine systems for dependency resolution and runtime wiring.
        /// </summary>
        public IModuleContext Context => moduleContext;

        /// <summary>
        ///     Provides access to the internal module registry which stores
        ///     all registered engine modules and maintains lookup consistency
        ///     across lifecycle phases.
        /// </summary>
        public IModuleRegistry Registry => moduleRegistry;

        /// <summary>
        /// 
        /// </summary>
        public IModuleServices Services => moduleServices;

        /// <summary>
        /// 
        /// </summary>
        public IModuleServiceRegistry ServiceRegistry => moduleServiceRegistry;

        /// <summary>
        ///     Returns the total number of registered modules in the current
        ///     execution order of the orchestrator.
        /// </summary>
        public int ModuleCount => order.Count;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="EngineOrchestrator"/>
        ///     using the provided logger, module context, and module registry.
        ///     
        ///     <para>
        ///         This constructor is typically not called directly. Instead,
        ///         use <see cref="Create"/> to ensure all dependencies are
        ///         correctly wired and consistent.
        ///     </para>
        /// </summary>
        /// <param name="logger">
        ///     Engine-wide logging instance used for lifecycle tracking,
        ///     debugging, and diagnostics.
        /// </param>
        /// <param name="moduleContext">
        ///     Shared runtime context used to resolve and wire module dependencies.
        /// </param>
        /// <param name="moduleRegistry">
        ///     Central registry responsible for storing and managing module
        ///     instances across all lifecycle phases.
        /// </param>
        public EngineOrchestrator(
            ILogger                logger,
            IModuleContext         moduleContext,
            IModuleRegistry        moduleRegistry,
            IModuleServices        moduleServices,
            IModuleServiceRegistry moduleServiceRegistry
            )
        {
            this.logger = logger;

            this.moduleContext  = moduleContext;
            this.moduleRegistry = moduleRegistry;

            this.moduleServices        = moduleServices;
            this.moduleServiceRegistry = moduleServiceRegistry;
        }

        // ════════════════════════════════════════════════════════════
        // FACTORY
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a fully wired instance of <see cref="EngineOrchestrator"/>
        ///     including its required <see cref="ModuleContext"/> and
        ///     <see cref="ModuleRegistry"/>.
        ///     
        ///     <para>
        ///         This factory ensures that all core composition components
        ///         are created in a consistent and valid configuration, avoiding
        ///         manual setup errors.
        ///     </para>
        /// </summary>
        /// <param name="logger">
        ///     Global engine logger shared across all engine subsystems.
        /// </param>
        /// <returns>
        ///     A fully initialized and ready-to-use engine orchestrator instance.
        /// </returns>
        public static EngineOrchestrator Create(
            ILogger logger
            )
        {
            var context  = new ModuleContext(logger);
            var registry = new ModuleRegistry(context);

            var services         = new ModuleServices(logger);
            var servicesRegistry = new ModuleServiceRegistry(services);

            return new EngineOrchestrator(
                logger,
                context,
                registry,
                services,
                servicesRegistry
            );
        }

        // ════════════════════════════════════════════════════════════
        // MODULE REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers a module into both the internal registry and the
        ///     execution order list.
        ///     
        ///     <para>
        ///         Registration ensures deterministic execution order during
        ///         all lifecycle phases such as build, config, wire, validate,
        ///         activate, runtime, and dispose.
        ///     </para>
        /// </summary>
        /// <typeparam name="TModule">
        ///     Concrete module type implementing <see cref="IModule"/>.
        ///     The type is inferred automatically from the provided instance.
        /// </typeparam>
        /// <param name="module">
        ///     The module instance to register within the engine orchestrator.
        /// </param>
        public void Register<TModule>(TModule module)
            where TModule : class, IModule
        {
            moduleRegistry.Register(module);
            order.Add(module);

            logger.Info(
                LogCategory,
                LogContext,
                $"Registered module: {module.Name} ({order.Count} total)"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUN LIFECYCLE PHASES
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Executes the build phase across all registered modules that
        ///     implement <see cref="IBuildableModule"/>.
        ///     
        ///     <para>
        ///         The build phase is responsible for allocating internal
        ///         resources, preparing module state, and performing early
        ///         initialization logic that does not depend on other modules.
        ///     </para>
        /// </summary>
        public void RunBuildPhase()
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
        // CONFIG PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Executes the configuration phase across all modules implementing
        ///     <see cref="IConfigurableModule"/>.
        ///     
        ///     <para>
        ///         During this phase, modules typically load configuration values,
        ///         initialize runtime parameters, and prepare settings required
        ///         for dependency wiring.
        ///     </para>
        /// </summary>
        public void RunConfigPhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module config phase"
            );

            foreach (var module in order)
            {
                if (module is IConfigurableModule configurable)
                {
                    configurable.Config();
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // WIRE PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Executes the wiring phase across all modules implementing
        ///     <see cref="IWireableModule"/>.
        ///     
        ///     <para>
        ///         In this phase, modules are connected to the shared
        ///         <see cref="IModuleContext"/> to resolve dependencies
        ///         and establish inter-module communication.
        ///     </para>
        /// </summary>
        public void RunWirePhase()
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
                    wireable.Wire(
                        moduleContext
                    );
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Executes validation across all modules implementing
        ///     <see cref="IValidatableModule"/>.
        ///     
        ///     <para>
        ///         This phase ensures that all modules are in a consistent
        ///         and valid state before activation or runtime execution.
        ///     </para>
        /// </summary>
        public void RunValidatePhase()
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
        /// <summary>
        ///     Executes the activation phase across all modules implementing
        ///     <see cref="IActivatableModule"/>.
        ///     
        ///     <para>
        ///         This phase transitions modules into an active runtime-ready
        ///         state. At this point, all dependencies must be fully resolved.
        ///     </para>
        /// </summary>
        /// <param name="builder">
        ///     Engine loop builder used to configure runtime execution pipelines.
        ///     (Currently reserved for future activation-stage integration.)
        /// </param>
        public void RunActivatePhase(IEngineLoopBuilder builder)
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module activate phase"
            );

            foreach (var module in order)
            {
                if (module is IActivatableModule activateable)
                {
                    activateable.Activate(
                        moduleServices
                    );
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Executes the runtime phase across all modules implementing
        ///     <see cref="IRuntimeModule"/>.
        ///     
        ///     <para>
        ///         This phase is called continuously during engine execution
        ///         and is responsible for per-frame or per-tick module logic.
        ///     </para>
        /// </summary>
        /// <param name="registry">
        ///     Runtime registry used to coordinate runtime execution and
        ///     system-level loop integration.
        /// </param>
        public void RunRuntimePhase(IRuntimeRegistry registry)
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
        ///     Executes the dispose phase in reverse registration order.
        ///     
        ///     <para>
        ///         This ensures that dependencies are torn down safely in the
        ///         opposite order of their initialization, preventing invalid
        ///         state access during shutdown.
        ///     </para>
        /// </summary>
        /// <remarks>
        ///     Only modules implementing <see cref="IDisposableModule"/> are
        ///     included in this phase.
        ///     
        ///     Disposal is automatically triggered by
        ///     <see cref="Core.Window.WindowManager.OnClose"/>.
        /// </remarks>
        public void RunDisposePhase()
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
