using TKingEngine.API.Core.Time;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Modules.Time.Facade;
using TKingEngine.Modules.Time.State;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Root composition module for the engine time subsystem.
    /// </summary>
    internal sealed class TimeModule : IModule
    {
        private readonly ILogger _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(TimeModule);

        /// <summary>Internal time source consumed by the engine loop.</summary>
        internal TimeState Manager { get; private set; } = null!;

        /// <summary>Internal facade adapting engine time to the public API.</summary>
        public TimeFacade Facade { get; private set; } = null!;

        /// <summary>Public time contract exposed to engine consumers.</summary>
        public ITime Time => Facade;

        public string Name => "Time";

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

        public void Build()
        {
            _logger.Info(LogCategory, LogContext, "Build started");

            Manager = new TimeState();
            Facade = new TimeFacade(Manager);
        }

        public void Config()
            => _logger.Debug(LogCategory, LogContext, "Config skipped");

        public void Wire(IModuleContext context, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);

            Manager.BindThreadingContext(services.Get<global::TKingEngine.Internal.Core.Threading.IEngineThreadingContext>());
        }

        public void Validate()
        {
            _logger.Info(LogCategory, LogContext, "Validating time module");

            if (Manager is null)
                throw new InvalidOperationException("The time manager was not built.");

            if (Facade is null)
                throw new InvalidOperationException("The time facade was not built.");

            if (Time is null)
                throw new InvalidOperationException("The public time contract was not initialized.");
        }

        public void Activate()
            => _logger.Debug(LogCategory, LogContext, "Activate completed");

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            // EngineLoop drives Manager through ITimeUpdater; no second runtime system is registered.
            _logger.Info(LogCategory, LogContext, "Runtime connected to EngineLoop timing");
        }

        public void Shutdown()
        {
            // Time state has no independent runtime activity.
        }

        public void Dispose()
        {
            _logger.Info(LogCategory, LogContext, "Dispose started");

            Facade = null!;
            Manager = null!;

            _logger.Info(LogCategory, LogContext, "Dispose completed");
        }
    }
}
