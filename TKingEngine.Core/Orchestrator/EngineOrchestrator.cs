using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Modules.Lifecycle;
using TKingEngine.Composition.Modules.Registry;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Composition.Services.Registry;

namespace TKingEngine.Core.Orchestrator
{
    /// <summary>
    ///     ⚙️ <b>Central module orchestration root</b> managing the complete composition lifecycle of registered engine modules.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧠 Maintains a deterministic module execution order and coordinates
    ///         the individual composition and runtime phases across all registered modules.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 The module lifecycle proceeds through the following phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="RunBuildPhase"/></term>
    ///                 <description>🏗️ <i>Executes module construction and internal system setup.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunConfigPhase"/></term>
    ///                 <description>🛠️ <i>Executes module configuration.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunWirePhase"/></term>
    ///                 <description>🔌 <i>Provides module and service contexts for dependency wiring.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunValidatePhase"/></term>
    ///                 <description>✅ <i>Executes module validation.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunActivatePhase"/></term>
    ///                 <description>🚀 <i>Activates modules for runtime execution.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunRuntimePhase"/></term>
    ///                 <description>🔁 <i>Provides the runtime registry for runtime component registration.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RunDisposePhase"/></term>
    ///                 <description>🧹 <i>Disposes registered modules in reverse registration order.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         📊 Modules are processed in registration order during composition
    ///         and runtime phases. Disposal is performed in reverse registration order.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related contexts and registries:</i>
    ///         <seealso cref="IModuleContext"/>
    ///         <seealso cref="IModuleRegistry"/>
    ///         <seealso cref="IServiceContext"/>
    ///         <seealso cref="IServiceRegistry"/>
    ///         <seealso cref="IRuntimeRegistry"/>
    ///     </para>
    /// </remarks>
    internal sealed class EngineOrchestrator
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for module orchestration diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category used for orchestration messages.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;
        /// <summary>🧭 <i>Logging context identifying the orchestrator.</i></summary>
        private static readonly string      LogContext  = "Orchestrator";

        /// <summary>🧩 <i>Shared module context used for module dependency resolution.</i></summary>
        private readonly IModuleContext  moduleContext;
        /// <summary>📚 <i>Module registry managing registered module instances and their ownership.</i></summary>
        private readonly IModuleRegistry moduleRegistry;

        /// <summary>🧷 <i>Service context providing type-based runtime service lookup.</i></summary>
        private readonly IServiceContext  serviceContext;
        /// <summary>🧺 <i>Service registry providing composition-time service registration.</i></summary>
        private readonly IServiceRegistry serviceRegistry;

        /// <summary>📊 <i>Ordered collection containing registered modules in execution order.</i></summary>
        private readonly List<IModule> order = new();
        private bool disposed;
        private bool runtimeShutdownComplete;
        private int shutdownStarted;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧩 Shared module context used for module dependency resolution.</summary>
        public IModuleContext Context => moduleContext;

        /// <summary>🧺 Service registration gateway used during module composition.</summary>
        public IServiceRegistry ServiceRegistry => serviceRegistry;

        /// <summary>📊 Total number of modules registered in the orchestration pipeline.</summary>
        public int ModuleCount => order.Count;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="EngineOrchestrator"/> class.
        /// </summary>
        /// <remarks>
        ///     🔗 Stores the supplied composition contexts, registries, and logging service
        ///     used throughout the module lifecycle.
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logger used for orchestration diagnostics.</i></param>
        /// <param name="moduleContext">🧩 <i>Module context used for dependency resolution.</i></param>
        /// <param name="moduleRegistry">📚 <i>Module registry managing registered modules.</i></param>
        /// <param name="serviceContext">🧷 <i>Service context providing service lookup.</i></param>
        /// <param name="serviceRegistry">🧺 <i>Service registry used for service registration.</i></param>
        public EngineOrchestrator(
            ILogger          logger,
            IModuleContext   moduleContext,
            IModuleRegistry  moduleRegistry,
            IServiceContext  serviceContext,
            IServiceRegistry serviceRegistry
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(moduleContext);
            ArgumentNullException.ThrowIfNull(moduleRegistry);
            ArgumentNullException.ThrowIfNull(serviceContext);
            ArgumentNullException.ThrowIfNull(serviceRegistry);

            this.logger = logger;

            this.moduleContext  = moduleContext;
            this.moduleRegistry = moduleRegistry;

            this.serviceContext  = serviceContext;
            this.serviceRegistry = serviceRegistry;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ <b>Creates</b> a fully wired <see cref="EngineOrchestrator"/> instance with its composition infrastructure.
        /// </summary>
        /// <remarks>
        ///     🧩 Creates the module context, module registry, service context,
        ///     and service registry required by the orchestrator.
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logger used for orchestration diagnostics.</i></param>
        /// <returns>A fully configured <see cref="EngineOrchestrator"/> instance.</returns>
        public static EngineOrchestrator Create(ILogger logger)
        {
            var context  = new ModuleContext(logger);
            var registry = new ModuleRegistry(context);

            var serviceContext  = new ServiceContext(logger);
            var serviceRegistry = new ServiceRegistry(serviceContext);

            return new EngineOrchestrator(
                logger,
                context,
                registry,
                serviceContext,
                serviceRegistry
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MODULE REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 <b>Registers</b> a module with the orchestrator and adds it to the execution order.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         📊 The module is registered with the underlying module registry
        ///         and appended to the deterministic orchestration order.
        ///     </para>
        ///
        ///     <para>
        ///         🔄 Registration order is preserved during all forward lifecycle phases.
        ///     </para>
        /// </remarks>
        /// <typeparam name="TModule">The module type implementing <see cref="IModule"/>.</typeparam>
        /// <param name="module">🧩 <i>Module instance to register.</i></param>
        public void Register<TModule>(TModule module) where TModule : class, IModule
        {
            ArgumentNullException.ThrowIfNull(module);

            moduleRegistry.Register(module);

            order.Add(module);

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
        ///     🏗️ <b>Executes</b> the build phase for all registered <see cref="IBuildableModule"/> modules.
        /// </summary>
        /// <remarks>
        ///     📊 Modules are processed in registration order.
        ///     Only modules implementing <see cref="IBuildableModule"/> participate in this phase.
        /// </remarks>
        public void RunBuildPhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module build phase"
            );

            foreach (var module in order)
                if (module is IBuildableModule buildable)
                    buildable.Build();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ <b>Executes</b> the configuration phase for all registered <see cref="IConfigurableModule"/> modules.
        /// </summary>
        /// <remarks>
        ///     📊 Modules are processed in registration order.
        ///     Only modules implementing <see cref="IConfigurableModule"/> participate in this phase.
        /// </remarks>
        public void RunConfigPhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module config phase"
            );

            foreach (var module in order)
                if (module is IConfigurableModule configurable)
                    configurable.Config();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔌 <b>Executes</b> the wiring phase for all registered <see cref="IWireableModule"/> modules.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         📊 Modules are processed in registration order.
        ///     </para>
        ///
        ///     <para>
        ///         🧩 Each participating module receives the shared
        ///         <see cref="IModuleContext"/> and <see cref="IServiceContext"/>
        ///         used for dependency and service resolution.
        ///     </para>
        /// </remarks>
        public void RunWirePhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module wire phase"
            );

            foreach (var module in order)
                if (module is IWireableModule wireable)
                    wireable.Wire(
                        moduleContext,
                        serviceContext
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ✅ <b>Executes</b> the validation phase for all registered <see cref="IValidatableModule"/> modules.
        /// </summary>
        /// <remarks>
        ///     📊 Modules are processed in registration order.
        ///     Only modules implementing <see cref="IValidatableModule"/> participate in this phase.
        /// </remarks>
        public void RunValidatePhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module validate phase"
            );

            foreach (var module in order)
                if (module is IValidatableModule validatable)
                    validatable.Validate();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 <b>Executes</b> the activation phase for all registered <see cref="IActivatableModule"/> modules.
        /// </summary>
        /// <remarks>
        ///     📊 Modules are processed in registration order.
        ///     Only modules implementing <see cref="IActivatableModule"/> participate in this phase.
        /// </remarks>
        public void RunActivatePhase()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Running module activate phase"
            );

            foreach (var module in order)
                if (module is IActivatableModule activateable)
                    activateable.Activate();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔁 <b>Executes</b> the runtime registration phase for all registered <see cref="IRuntimeableModule"/> modules.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         📊 Modules are processed in registration order.
        ///     </para>
        ///
        ///     <para>
        ///         📜 Each participating module receives the supplied
        ///         <see cref="IRuntimeRegistry"/> for runtime component registration.
        ///     </para>
        /// </remarks>
        /// <param name="registry">📜 <i>Runtime registry supplied to participating modules.</i></param>
        public void RunRuntimePhase(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            logger.Info(
                LogCategory,
                LogContext,
                "Running module runtime phase"
            );

            foreach (var module in order)
                if (module is IRuntimeableModule runtimeable)
                    runtimeable.Runtime(registry);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        public void RunShutdownPhase()
        {
            if (Interlocked.Exchange(ref shutdownStarted, 1) != 0)
                return;

            logger.Info(LogCategory, LogContext, "Running module shutdown phase (reverse order)");
            var failures = new List<Exception>();

            for (int i = order.Count - 1; i >= 0; i--)
            {
                if (order[i] is IShutdownableModule shutdownable)
                {
                    logger.Info(LogCategory, LogContext,
                        $"Module shutdown: {order[i].Name}");
                    try
                    {
                        shutdownable.Shutdown();
                    }
                    catch (Exception exception)
                    {
                        failures.Add(new InvalidOperationException(
                            $"Module shutdown failed: {order[i].Name}.",
                            exception));
                    }
                }
            }

            logger.Info(LogCategory, LogContext, "Module shutdown phase completed");

            if (failures.Count == 1)
                ExceptionDispatchInfo.Capture(failures[0]).Throw();

            if (failures.Count > 1)
                throw new AggregateException("One or more module shutdown operations failed.", failures);
        }

        public void AcknowledgeRuntimeShutdownComplete()
        {
            if (Volatile.Read(ref shutdownStarted) == 0)
                throw new InvalidOperationException("Runtime shutdown cannot complete before shutdown has started.");

            if (disposed)
                throw new InvalidOperationException("Runtime shutdown cannot complete after module disposal.");

            runtimeShutdownComplete = true;
        }

        /// <summary>
        ///     🧹 <b>Executes</b> the disposal phase for all registered <see cref="IDisposableModule"/> modules.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         🔄 Modules are processed in reverse registration order.
        ///     </para>
        ///
        ///     <para>
        ///         🧹 Only modules implementing <see cref="IDisposableModule"/> participate
        ///         and receive their disposal call during teardown.
        ///     </para>
        /// </remarks>
        public void RunDisposePhase()
        {
            if (disposed)
                return;

            if (!runtimeShutdownComplete)
                throw new InvalidOperationException(
                    "Module disposal requires verified runtime shutdown completion.");

            logger.Info(
                LogCategory,
                LogContext,
                "Running module dispose phase (reverse order)"
            );

            var failures = new List<Exception>();

            for (int i = order.Count - 1; i >= 0; i--)
                if (order[i] is IDisposableModule disposable)
                {
                    logger.Info(LogCategory, LogContext,
                        $"[DISPOSE TRACE] {order[i].Name} BEGIN");
                    try
                    {
                        disposable.Dispose();
                        logger.Info(LogCategory, LogContext,
                            $"[DISPOSE TRACE] {order[i].Name} END");
                    }
                    catch (Exception exception)
                    {
                        failures.Add(new InvalidOperationException(
                            $"Module disposal failed: {order[i].Name}.",
                            exception));
                    }
                }

            if (failures.Count > 0)
            {
                Exception failure = failures.Count == 1
                    ? failures[0]
                    : new AggregateException("One or more module disposal operations failed.", failures);

                throw failure;
            }

            disposed = true;

            logger.Info(
                LogCategory,
                LogContext,
                "Module dispose phase completed"
            );
        }
    }
}
