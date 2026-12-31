using System.Runtime.ExceptionServices;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Context;
using TKingEngine.Core.Module.Lifecycle;
using TKingEngine.Core.Module.Registry;
using TKingEngine.Core.Services;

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
        ///                 <term><see cref="RunConfigurePhase"/></term>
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
        ///                 <term><see cref="RunDisposedPhase"/></term>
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
    internal sealed class EngineOrchestrator : TKingEngine.Core.Runtime.Contracts.IEngineOrchestratorContract
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Logger used for module orchestration diagnostics.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging category used for orchestration messages.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Core;

        /// <summary>🧭 <i>Logging context identifying the orchestrator.</i></summary>
        private static readonly string      LogContext  = "Orchestrator";

        /// <summary>🧷 <i>Service context providing type-based runtime service lookup.</i></summary>
        private readonly IServiceContext  _serviceContext;

        /// <summary>🧺 <i>Service registry providing composition-time service registration.</i></summary>
        private readonly IServiceRegistry _serviceRegistry;

        /// <summary>📊 <i>Ordered collection containing registered modules in execution order.</i></summary>
        private readonly ModuleRegistry     _moduleRegistry = new();
        private readonly HashSet<IModule>   _disposedModules = new();
        private readonly HashSet<IModule>   _shutdownModules = new();
        private          OrchestrationPhase _phase = OrchestrationPhase.Created;
        private          bool               _disposed;
        private          bool               _runtimeShutdownComplete;
        private          int                _shutdownStarted;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧺 Service registration gateway used during module composition.</summary>
        public IServiceRegistry ServiceRegistry => _serviceRegistry;

        /// <summary>🧩 Write-only module registration gateway used during composition.</summary>
        public IModuleRegistry ModuleRegistry => _moduleRegistry;

        /// <summary>📊 Total number of modules registered in the orchestration pipeline.</summary>
        public int ModuleCount => _moduleRegistry.OrderedModules.Count;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="EngineOrchestrator"/> class.
        /// </summary>
        /// <remarks>
        ///     🔗 Stores the module registry, backend service context, service registry, and logger.
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logger used for orchestration diagnostics.</i></param>
        /// <param name="serviceContext">🧷 <i>Service context providing service lookup.</i></param>
        /// <param name="serviceRegistry">🧺 <i>Service registry used for service registration.</i></param>
        public EngineOrchestrator(
            ILogger          logger,
            IServiceContext  serviceContext,
            IServiceRegistry serviceRegistry
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(serviceContext);
            ArgumentNullException.ThrowIfNull(serviceRegistry);

            this._logger = logger;

            this._serviceContext  = serviceContext;
            this._serviceRegistry = serviceRegistry;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FACTORY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ <b>Creates</b> a fully wired <see cref="EngineOrchestrator"/> instance with its composition infrastructure.
        /// </summary>
        /// <remarks>
        ///     🧩 Creates the service context and registry required by the orchestrator.
        /// </remarks>
        /// <param name="logger">🖨️ <i>Logger used for orchestration diagnostics.</i></param>
        /// <returns>A fully configured <see cref="EngineOrchestrator"/> instance.</returns>
        public static EngineOrchestrator Create(ILogger logger)
        {
            var serviceContext  = new ServiceContext(logger);
            var serviceRegistry = new ServiceRegistry(serviceContext);

            return new EngineOrchestrator(
                logger,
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
            if (_phase != OrchestrationPhase.Created)
                throw new InvalidOperationException(
                    "Modules can only be registered before Build begins."
                    );

            _moduleRegistry.Register(module);

            _logger.Info(
                LogCategory,
                LogContext,
                $"Registered module: {module.Name} ({_moduleRegistry.OrderedModules.Count} total)"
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
            _logger.Info(
                LogCategory,
                LogContext,
                "Running module build phase"
                );

            RunPhase(
                OrchestrationPhase.Created,
                OrchestrationPhase.Built,
                "Build",
                module => module.Build()
                );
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
        public void RunConfigurePhase()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Running module config phase"
                );

            RunPhase(OrchestrationPhase.Built, OrchestrationPhase.Configured,
                "Configure", module => module.Configure()
            );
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
        ///         the shared <see cref="IServiceContext"/> used for service resolution.
        ///     </para>
        /// </remarks>
        public void RunWirePhase()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Running module wire phase"
                );

            RunPhase(OrchestrationPhase.Configured, OrchestrationPhase.Wired,
                "Wire", module => module.Wire(new ModuleContext(_moduleRegistry, module), _serviceContext)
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
            _logger.Info(
                LogCategory,
                LogContext,
                "Running module validate phase"
                );

            RunPhase(OrchestrationPhase.Wired, OrchestrationPhase.Validated,
                "Validate", module => module.Validate()
            );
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
            _logger.Info(
                LogCategory,
                LogContext,
                "Running module activate phase"
                );

            RunPhase(OrchestrationPhase.Validated, OrchestrationPhase.Activated,
                "Activate", module => module.Activate()
            );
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

            _logger.Info(
                LogCategory,
                LogContext,
                "Running module runtime phase"
                );

            RunPhase(OrchestrationPhase.Activated, OrchestrationPhase.Runtime,
                "Runtime", module => module.Runtime(registry)
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE PHASE
        // ════════════════════════════════════════════════════════════════════════════════
        public void RunShutdownPhase()
        {
            if (Interlocked.Exchange(ref _shutdownStarted, 1) != 0)
                return;

            if (_phase is not (OrchestrationPhase.Runtime or OrchestrationPhase.Faulted))
                throw new InvalidOperationException(
                    $"Shutdown cannot run while orchestration is in phase {_phase}."
                    );

            _phase = OrchestrationPhase.Shutdown;

            _logger.Info(
                LogCategory,
                LogContext,
                "Running module shutdown phase (reverse order)"
                );
            var failures = new List<Exception>();

            for (int i = _order.Count - 1; i >= 0; i--)
            {
                if (_order[i] is IShutdownableModule shutdownable)
                {
                    if (_shutdownModules.Contains(_order[i]))
                        continue;

                    _logger.Info(LogCategory, LogContext,
                        $"Module shutdown: {_order[i].Name}"
                    );
                    try
                    {
                        shutdownable.Shutdown();
                        _shutdownModules.Add(_order[i]);
                    }

                    catch (Exception exception)
                    {
                        failures.Add(new InvalidOperationException(
                            $"Module shutdown failed: {_order[i].Name}.",
                            exception
                            )
                        );
                    }
                }
            }

            _logger.Info(
                LogCategory,
                LogContext,
                "Module shutdown phase completed"
                );

            if (failures.Count == 1)
                ExceptionDispatchInfo.Capture(failures[0]).Throw();

            if (failures.Count > 1)
                throw new AggregateException(
                    "One or more module shutdown operations failed.",
                    failures
                    );
        }

        public void AcknowledgeRuntimeShutdownComplete()
        {
            if (Volatile.Read(ref _shutdownStarted) == 0)
                throw new InvalidOperationException(
                    "Runtime shutdown cannot complete before shutdown has started."
                    );

            if (_disposed)
                throw new InvalidOperationException(
                    "Runtime shutdown cannot complete after module disposal."
                    );

            if (_phase != OrchestrationPhase.Shutdown)
                throw new InvalidOperationException(
                    "Runtime shutdown completion requires the Shutdown phase."
                    );

            _runtimeShutdownComplete = true;
        }

        /// <summary>
        ///     Runs the required Disposed phase for every registered module.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         🔄 Modules are processed in reverse registration order.
        ///     </para>
        ///
        ///     <para>
        ///         Every module participates; failures do not prevent later modules from cleanup.
        ///     </para>
        /// </remarks>
        public void RunDisposedPhase()
        {
            if (_disposed)
                return;

            if (!_runtimeShutdownComplete)
                throw new InvalidOperationException(
                    "Module disposal requires verified runtime shutdown completion."
                    );

            if (_phase != OrchestrationPhase.Shutdown)
                throw new InvalidOperationException(
                    $"Disposed cannot run while orchestration is in phase {_phase}."
                    );

            RequireRoleIfAvailable(ThreadRole.Platform);

            _logger.Info(
                LogCategory,
                LogContext,
                "Running module Disposed phase (reverse order)"
                );

            var failures = new List<Exception>();

            for (int i = _order.Count - 1; i >= 0; i--)
            {
                var module = _order[i];
                if (_disposedModules.Contains(module))
                    continue;

                _logger.Info(LogCategory, LogContext,
                    $"[DISPOSE TRACE] {module.Name} BEGIN"
                );
                try
                {
                    _disposedModules.Add(module);
                    module.Disposed();
                    _logger.Info(LogCategory, LogContext,
                        $"[DISPOSE TRACE] {module.Name} END"
                    );
                }

                catch (Exception exception)
                {
                    failures.Add(new InvalidOperationException(
                        $"Module disposal failed: {module.Name}.",
                        exception
                        )
                    );
                }
            }

            _disposed = true;
            _phase = OrchestrationPhase.Disposed;

            if (failures.Count > 0)
            {
                Exception failure = failures.Count == 1
                    ? failures[0]
                    : new AggregateException(
                        "One or more module disposal operations failed.",
                        failures
                        );

                throw failure;
            }

            _logger.Info(
                LogCategory,
                LogContext,
                "Module Disposed phase completed"
                );
        }

        /// <summary>Rolls back a failed, not-yet-activated composition on the composing thread.</summary>
        public void RollbackComposition()
        {
            if (_disposed)
                return;

            if (_phase >= OrchestrationPhase.Activated && _phase != OrchestrationPhase.Faulted)
                throw new InvalidOperationException(
                    "An activated composition must be stopped through the runtime shutdown coordinator."
                    );

            _phase = OrchestrationPhase.Faulted;
            List<Exception> failures = RollbackAfterFailure(activeModule: null, disposeImmediately: true);
            if (failures.Count == 1)
                ExceptionDispatchInfo.Capture(failures[0]).Throw();
            if (failures.Count > 1)
                throw new AggregateException(
                    "Composition rollback failed.",
                    failures
                    );
        }

        /// <summary>Disposes Render-affine modules while the Render thread is still alive.</summary>
        public void RunRenderDisposedPhase()
        {
            RequireRoleIfAvailable(ThreadRole.Render);
            var failures = new List<Exception>();
            for (int i = _order.Count - 1; i >= 0; i--)
            {
                IModule module = _order[i];
                if (module.DisposalAffinity != ModuleDisposalAffinity.Render ||
                    _disposedModules.Contains(module))
                    continue;

                try
                {
                    _disposedModules.Add(module);
                    module.Disposed();
                }

                catch (Exception exception)
                {
                    failures.Add(new InvalidOperationException(
                        $"Render-affine module disposal failed: {module.Name}.", exception
                        )
                    );
                }
            }

            if (failures.Count == 1)
                ExceptionDispatchInfo.Capture(failures[0]).Throw();
            if (failures.Count > 1)
                throw new AggregateException(
                    "One or more Render-affine module disposals failed.",
                    failures
                    );
        }
        private IReadOnlyList<IModule> _order => _moduleRegistry.OrderedModules;

        private void RunPhase(
            OrchestrationPhase expected,
            OrchestrationPhase completed,
            string             phaseName,
            Action<IModule>    execute
            )
        {
            if (_phase != expected)
                throw new InvalidOperationException(
                    $"The {phaseName} phase requires orchestration phase {expected}; current phase is {_phase}."
                    );

            IModule? activeModule = null;
            try
            {
                foreach (IModule module in _order)
                {
                    activeModule = module;
                    execute(module);
                }
                _phase = completed;
            }

            catch (Exception phaseFailure)
            {
                _phase = OrchestrationPhase.Faulted;
                List<Exception> rollbackFailures = RollbackAfterFailure(
                    activeModule,
                    disposeImmediately: completed < OrchestrationPhase.Activated
                    );
                if (rollbackFailures.Count == 0)
                    ExceptionDispatchInfo.Capture(phaseFailure).Throw();

                rollbackFailures.Insert(0, new InvalidOperationException(
                    $"The {phaseName} phase failed.", phaseFailure
                    )
                );
                throw new AggregateException(
                    $"The {phaseName} phase failed and rollback reported errors.", rollbackFailures
                    );
            }
        }

        private List<Exception> RollbackAfterFailure(IModule? activeModule, bool disposeImmediately)
        {
            var failures = new List<Exception>();

            // Stop module-owned background activity before any rollback disposal.
            for (int i = _order.Count - 1; i >= 0; i--)
            {
                IModule module = _order[i];
                if (_shutdownModules.Contains(module))
                    continue;

                try
                {
                    module.Shutdown();
                    _shutdownModules.Add(module);
                }

                catch (Exception exception)
                {
                    failures.Add(new InvalidOperationException(
                        $"Rollback shutdown failed: {module.Name}.", exception
                        )
                    );
                }
            }

            // Once activation begins the runtime coordinators may have started worker-side
            // activity. Final disposal is deferred until Core has stopped the runtime.
            if (!disposeImmediately)
                return failures;

            for (int i = _order.Count - 1; i >= 0; i--)
            {
                IModule module = _order[i];
                if (_disposedModules.Contains(module))
                    continue;

                if (module.DisposalAffinity == ModuleDisposalAffinity.Render)
                {
                    // Never violate affinity during rollback. If no Render runtime has
                    // started yet, report that this resource could not be safely released.
                    failures.Add(new InvalidOperationException(
                        $"Rollback could not dispose Render-affine module '{module.Name}' before the Render runtime existed."
                        )
                    );
                    continue;
                }

                try
                {
                    _disposedModules.Add(module);
                    module.Disposed();
                }

                catch (Exception exception)
                {
                    failures.Add(new InvalidOperationException(
                        $"Rollback disposal failed: {module.Name}.", exception
                        )
                    );
                }
            }

            if (_disposedModules.Count == _order.Count)
            {
                _disposed = true;
                _runtimeShutdownComplete = true;
                _shutdownStarted = 1;
                _phase = OrchestrationPhase.Disposed;
            }

            return failures;
        }

        private void RequireRoleIfAvailable(ThreadRole role)
        {
            if (_serviceContext.TryGet<IEngineThreadingContext>(out IEngineThreadingContext? threading))
                threading!.RequireRole(role);
        }

        private enum OrchestrationPhase
        {
            Created,
            Built,
            Configured,
            Wired,
            Validated,
            Activated,
            Runtime,
            Shutdown,
            Disposed,
            Faulted
        }
    }
}
