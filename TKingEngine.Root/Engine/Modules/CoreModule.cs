using Microsoft.Win32;
using Silk.NET.Windowing;
using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Core.Events;
using TKingEngine.Core.Time;
using TKingEngine.Modules.Input;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Core engine module responsible for providing fundamental runtime services
    ///     such as event dispatching and time management.
    /// </summary>
    /// <remarks>
    ///     This module belongs to the ROOT bootstrap layer and is initialized
    ///     during engine startup before the main runtime loop begins.
    /// </remarks>
    internal sealed class CoreModule :
        IModule,
        IBuildableModule,
        IWireableModule,
        IValidatableModule,
        IActivateableModule,
        IRuntimeModule,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "CoreModule";

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string        Name => "Core";

        /// <summary>
        ///     Global event bus used for engine-wide communication.
        /// </summary>
        public EventBus      EventBus { get; private set; } = null!;

        /// <summary>
        ///     Engine time system (frame + fixed-step timing).
        /// </summary>
        public TimeManager   Time     { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the core module with required engine services.
        /// </summary>
        public CoreModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "CoreModule constructed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Builds core runtime systems such as EventBus and TimeManager.
        /// </summary>
        public void Build()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Build started"
            );

            EventBus = new EventBus();
            Time     = new TimeManager();

            logger.Info(
                LogCategory,
                LogContext,
                "Build completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Wire(
            IModuleContext context
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Wire skipped"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Validates internal module state after wiring phase.
        ///     Ensures all required core systems are correctly initialized.
        /// </summary>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );
            
            ArgumentNullException.ThrowIfNull(EventBus, nameof(EventBus));
            ArgumentNullException.ThrowIfNull(Time,     nameof(Time));

            logger.Info(
                LogCategory,
                LogContext,
                "Validate completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Activate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped (no deferred activation)"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Runtime(
            IRuntimeRegistry registry
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Runtime skipped"
            );
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose skipped"
            );
        }
    }
}
