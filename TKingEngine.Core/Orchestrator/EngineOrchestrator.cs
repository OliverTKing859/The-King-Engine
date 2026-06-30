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
    ///     ⚙️ Central orchestration root of the engine responsible for managing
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
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Core;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "Orchestrator";

        // ═══ 🧩 Module resolution context
        private readonly IModuleContext  moduleContext;
        // ═══ 📚 Module registry (lifecycle ownership of modules)
        private readonly IModuleRegistry moduleRegistry;

        // ═══ 🧷 Runtime service container (type-based service access)
        private readonly IModuleServices moduleServices;
        // ═══ 🧺 Service registration gateway (composition-time only)
        private readonly IModuleServiceRegistry moduleServiceRegistry;

        // ═══ 📊 Deterministic module execution order
        private readonly List<IModule> order = new();

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>🧩 Shared module context for dependency resolution.</summary>
        public IModuleContext Context => moduleContext;

        /// <summary>🧺 Service registration gateway (composition-time only).</summary>
        public IModuleServiceRegistry ServiceRegistry => moduleServiceRegistry;

        /// <summary>📊 Number of registered modules in execution order.</summary>
        public int ModuleCount => order.Count;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of <see cref="EngineOrchestrator"/>.
        /// </summary>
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
        ///     🏗️ Creates a fully wired instance of the engine orchestrator.
        /// </summary>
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
        ///     📦 Registers a module into the engine execution pipeline.
        /// </summary>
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
        /// <summary>🏗️ Executes module build phase.</summary>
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
        /// <summary>⚙️ Executes module configuration phase.</summary>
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
        /// <summary>🔌 Executes module wiring phase.</summary>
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
        /// <summary>✅ Executes module validation phase.</summary>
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
        /// <summary>🚀 Executes module activation phase.</summary>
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
        /// <summary>🔄 Executes module runtime phase.</summary>
        public void RunRuntimePhase(IRuntimeRegistry registry)
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module runtime phase"
            );

            foreach (var module in order)
            {
                if (module is IRuntimeableModule runtimeable)
                {
                    runtimeable.Runtime(registry);
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE PHASE
        // ════════════════════════════════════════════════════════════
        /// <summary>🧹 Executes module disposal phase (reverse order).</summary>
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
