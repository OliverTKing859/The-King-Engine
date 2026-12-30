using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Time;
using TKingEngine.Internal.Core.Time.Timing;

using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Lifecycle;
using TKingEngine.Core.Services;

using TKingEngine.Modules.Time.Contracts;
using TKingEngine.Modules.Time.Facade;
using TKingEngine.Modules.Time.State;

namespace TKingEngine.Modules.Time
{
    /// <summary>
    ///     Root composition module for the engine time subsystem.
    /// </summary>
    internal sealed class TimeModule : IModule, ITimeContract
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string      LogContext  = nameof(TimeModule);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Internal time source consumed by the engine loop.</summary>
        internal TimeState  Manager { get; private set; } = null!;

        /// <summary>Internal facade adapting engine time to the public API.</summary>
        public TimeFacade Facade { get; private set; } = null!;

        /// <summary>Public time contract exposed to engine consumers.</summary>
        public TKingEngine.API.Core.Time.ITime Time => Facade;

        public string Name => "Time";
        public IReadOnlyCollection<string> Dependencies { get; } = [];
        public ModuleDisposalAffinity DisposalAffinity
            => ModuleDisposalAffinity.Platform;

        public IEngineTime EngineTime => Manager;
        public ITimeUpdater TimeUpdater => Manager;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public TimeModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "TimeModule constructed"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Build()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Build started"
                );

            Manager = new TimeState();
            Facade = new TimeFacade(Manager);
        }

        public void Configure()
            => _logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
                );

        public void Wire(IModuleContext modules, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);

            Manager.BindThreadingContext(services.Get<global::TKingEngine.Internal.Core.Threading.IEngineThreadingContext>());
        }

        public void Validate()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Validating time module"
                );

            if (Manager is null)
                throw new InvalidOperationException(
                    "The time manager was not built."
                    );

            if (Facade is null)
                throw new InvalidOperationException(
                    "The time facade was not built."
                    );

            if (Time is null)
                throw new InvalidOperationException(
                    "The public time contract was not initialized."
                    );
        }

        public void Activate()
            => _logger.Debug(
                LogCategory,
                LogContext,
                "Activate completed"
                );

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            // ═══ EngineLoop drives Manager through ITimeUpdater; no second runtime system is registered.
            _logger.Info(
                LogCategory,
                LogContext,
                "Runtime connected to EngineLoop timing"
                );
        }

        public void Shutdown()
        {
            // ═══ Time state has no independent runtime activity.
        }

        public void Disposed()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
                );

            Facade = null!;
            Manager = null!;

            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
                );
        }
    }
}
