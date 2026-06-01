using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Modules;
using TKingEngine.Abstractions.Engine.Modules.Context;
using TKingEngine.Abstractions.Engine.Modules.Lifecycle;

using TKingEngine.Core.Events;
using TKingEngine.Core.Time;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    /// Core engine module responsible for providing fundamental runtime services
    /// such as event dispatching and time management.
    /// </summary>
    /// <remarks>
    /// This module belongs to the ROOT bootstrap layer and is initialized
    /// during engine startup before the main runtime loop begins.
    /// </remarks>
    internal sealed class CoreModule : IEngineModule, IBuildableModule, IWireableModule, IValidatableModule, IActivateableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string Name => "Core";

        /// <summary>
        /// Engine logger shared across all core systems.
        /// </summary>
        public ILogger Logger { get; }

        /// <summary>
        /// Global event bus used for engine-wide communication.
        /// </summary>
        public EventBus      EventBus { get; private set; } = null!;

        /// <summary>
        /// Engine time system (frame + fixed-step timing).
        /// </summary>
        public TimeManager   Time     { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes the core module with required engine services.
        /// </summary>
        public CoreModule(ILogger logger)
        {
            Logger = logger;
            Logger.Debug($"ROOT:{Name}", "CoreModule constructed");
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Builds core runtime systems such as EventBus and TimeManager.
        /// </summary>
        public void Build()
        {
            Logger.Debug($"ROOT:{Name}", "Build phase started");

            EventBus = new EventBus();
            Time     = new TimeManager();

            Logger.Info($"ROOT:{Name}", "Build phase completed");
        }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Wires dependencies between modules.
        /// CoreModule has no external dependencies.
        /// </summary>
        public void Wire(IEngineModuleContext context)
        {
            Logger.Debug($"ROOT:{Name}", "Wire phase skipped (no dependencies)");
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Validates internal module state after wiring phase.
        /// Ensures all required core systems are correctly initialized.
        /// </summary>
        public void Validate()
        {
            Logger.Debug($"ROOT:{Name}", "Validate phase started");
            
            ArgumentNullException.ThrowIfNull(EventBus, nameof(EventBus));
            ArgumentNullException.ThrowIfNull(Time,     nameof(Time));

            Logger.Info($"ROOT:{Name}", "Validate phase completed");
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Activates runtime hooks after the engine loop has been created.
        /// CoreModule does not register runtime callbacks.
        /// </summary>
        public void Activate(IEngineLoopBuilder loop)
        {
            Logger.Debug($"ROOT:{Name}", "Activate phase skipped (no runtime hooks)");
        }
    }
}
