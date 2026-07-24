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
    ///     ⚙️ <b>Central orchestration</b> root of the engine responsible for managing
    ///     the <b>full module lifecycle</b> from construction through disposal.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧠 The <b>orchestrator</b> guarantees <b>deterministic execution order</b> and provides a <b>single
    ///         composition</b> entry point for all engine modules during startup and shutdown.
    ///     </para>
    ///
    ///     <para>
    ///         The <b>complete module lifecycle</b> is executed through distinct sequential phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="RunBuildPhase"/></term>
    ///                 <description>🏗️ <i>Builds structural module components for buildable modules.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunConfigPhase"/></term>
    ///                 <description>🛠️ <i>Configures internal settings and options across registered modules.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunWirePhase"/></term>
    ///                 <description>🔌 <i>Wires inter-module dependencies and registers shared services.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunValidatePhase"/></term>
    ///                 <description>✅ <i>Validates module integrity and checks required system bindings.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunActivatePhase"/></term>
    ///                 <description>🚀 <i>Activates operational components and prepares loop execution.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunRuntimePhase"/></term>
    ///                 <description>🔁 <i>Registers runtime execution components into the engine loop.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunDisposePhase"/></term>
    ///                 <description>🧹 <i>Disposes modules in reverse registration order during teardown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <see cref="IModuleContext"/>
    ///         <seealso cref="IModuleRegistry"/>
    ///         <seealso cref="IModuleServices"/>
    ///         <seealso cref="IModuleServiceRegistry"/>
    ///     </para>
    /// </remarks>
    public sealed class EngineOrchestrator
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "Orchestrator";

        /// <summary>🧩 <i>Shared module resolution context.</i></summary>
        private readonly IModuleContext  moduleContext;
        /// <summary>📚 <i>Registry holding module instances and lifetime ownership.</i></summary>
        private readonly IModuleRegistry moduleRegistry;

        /// <summary>🧷 <i>Service container for type-based runtime service lookup.</i></summary>
        private readonly IModuleServices        moduleServices;
        /// <summary>🧺 <i>Registration gateway for composition-time service binding.</i></summary>
        private readonly IModuleServiceRegistry moduleServiceRegistry;

        /// <summary>📊 <i>Deterministic module execution pipeline list.</i></summary>
        private readonly List<IModule> order = new();

        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>🧩 Shared module context for dependency resolution.</summary>
        public IModuleContext Context => moduleContext;

        /// <summary>🧺 Service registration gateway available during composition phase.</summary>
        public IModuleServiceRegistry ServiceRegistry => moduleServiceRegistry;

        /// <summary>📊 Total number of registered modules in execution order.</summary>
        public int ModuleCount => order.Count;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of the <see cref="EngineOrchestrator"/> class
        ///     with all required composition contexts, registries, and logging services.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This constructor is used for explicit dependency injection scenarios
        ///         where the composition infrastructure is already initialized.
        ///     </para>
        ///     <para>
        ///         For most use cases, prefer using the static <see cref="Create"/>
        ///         factory method which automatically wires all dependencies.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🧠 Logging instance used for engine orchestration diagnostics.</param>
        /// <param name="moduleContext">🧩 Shared context used for inter-module dependency resolution.</param>
        /// <param name="moduleRegistry">📚 Registry managing ownership and lifetime of registered modules.</param>
        /// <param name="moduleServices">🧷 Service container providing type-based service lookup.</param>
        /// <param name="moduleServiceRegistry">🧺 Composition-time gateway for registering module services.</param>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates a <b>fully wired instance</b> of the engine orchestrator
        ///     with all required dependencies <b>automatically initialized</b>.
        /// </summary>
        /// <param name="logger">🖨️ <i>Console logger for orchestration diagnostics.</i></param>
        /// <returns>A fully initialized <see cref="EngineOrchestrator"/> instance ready for module registration.</returns>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // MODULE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Registers a module into the <b>engine execution pipeline</b>
        ///     and adds it to the <b>deterministic execution order</b>.
        /// </summary>
        /// <remarks>
        ///     <b>Modules</b> are executed in the <b>exact order</b> they are registered.
        ///     Registration order is preserved across <b>all lifecycle phases</b>.
        /// </remarks>
        /// <typeparam name="TModule">The module type implementing <see cref="IModule"/>.</typeparam>
        /// <param name="module">🧩 <i>The module instance to register.</i></param>
        public void Register<TModule>(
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

            logger.Info(
                LogCategory,
                LogContext,
                $"Registered module: {module.Name} ({order.Count} total)"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUN LIFECYCLE PHASES
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ <b>Executes</b> the module <b>build phase</b> for all registered modules
        ///     that implement <see cref="IBuildableModule"/>.
        /// </summary>
        /// <remarks>
        ///     This phase <b>constructs module-internal systems</b> and initializes data structures.
        ///     Executed synchronously on the main thread in registration order.
        /// </remarks>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ <b>Executes</b> the module <b>configuration phase</b> for all registered modules
        ///     that implement <see cref="IConfigurableModule"/>.
        /// </summary>
        /// <remarks>
        ///     This phase <b>applies module configuration</b> and prepares modules for activation.
        ///     Executed synchronously on the main thread in registration order.
        /// </remarks>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 <b>Executes</b> the module <b>wiring phase</b> for all registered modules
        ///     that implement <see cref="IWireableModule"/> by establishing
        ///     required dependencies and shared service connections.
        /// </summary>
        /// <remarks>
        ///     Modules are processed in registration order.
        ///     The phase <b>provides access to the module context</b> and service container
        ///     required for dependency resolution.
        /// </remarks>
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
                        moduleContext,
                        moduleServices
                    );
                }
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ✅ <b>Executes</b> the module <b>validation phase</b> for all registered modules
        ///     that implement <see cref="IValidatableModule"/>.
        /// </summary>
        /// <remarks>
        ///     This phase <b>validates module state</b> and ensures all dependencies are satisfied.
        ///     Executed synchronously on the main thread in registration order.
        /// </remarks>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 <b>Executes</b> the module <b>activation phase</b> for all registered modules
        ///     that implement <see cref="IActivatableModule"/> and prepares them
        ///     for runtime execution.
        /// </summary>
        /// <remarks>
        ///     Modules are processed in registration order.
        ///     Activation should <b>complete all runtime initialization</b> required
        ///     before entering the engine execution loop.
        /// </remarks>
        /// <param name="builder">🏗️ <i>Engine loop builder used during activation to configure runtime loop components.</i></param>
        public void RunActivatePhase(
            IEngineLoopBuilder builder
            )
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
                    activateable.Activate();
                }
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔁 <b>Executes</b> the module <b>runtime registration phase</b> for all registered modules
        ///     that implement <see cref="IRuntimeableModule"/>.
        /// </summary>
        /// <remarks>
        ///     Modules are processed in registration order.
        ///     Each <b>runtime-capable module</b> receives the shared runtime registry
        ///     to register its execution components.
        /// </remarks>
        /// <param name="registry">📜 <i>Runtime registry used by modules to register runtime execution components.</i></param>
        public void RunRuntimePhase(
            IRuntimeRegistry registry
            )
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

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 <b>Executes</b> the module <b>disposing phase</b> for all registered modules
        ///     that implement <see cref="IDisposableModule"/> in reverse order.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This phase disposes modules and <b>releases allocated resources</b>.
        ///         Cleanup is performed in <b>reverse registration order</b> to ensure
        ///         proper dependency teardown.
        ///     </para>
        ///     <para>
        ///         Executed synchronously on the main thread.
        ///     </para>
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
