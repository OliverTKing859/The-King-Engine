using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Modules;
using TKingEngine.Abstractions.Engine.Modules.Context;
using TKingEngine.Abstractions.Engine.Modules.Lifecycle;
using TKingEngine.Core.Events;
using TKingEngine.Core.Time;

using TKingEngine.Infrastructure.Logger;

namespace TKingEngine.Root.Engine.Modules
{
    public sealed class CoreModule : IEngineModule, IBuildableModule, IWireableModule, IValidatableModule, IActivateableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string Name => "Core";

        public ConsoleLogger Logger   { get; private set; } = null!;
        public EventBus      EventBus { get; private set; } = null!;
        public TimeManager   Time     { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        public void Build()
        {
            Logger   = new ConsoleLogger();

            Logger.MinimumLevel = LogLevel.Debug;

            Logger.Disable("ROOT", LogLevel.Debug);
            Logger.DisableCategory("INPUT");
            Logger.Disable("WINDOW", LogLevel.Debug);
            Logger.Disable("LIFECYCLE", LogLevel.Debug);

            EventBus = new EventBus();
            Time     = new TimeManager();

            Logger.Info("ROOT", "Core Build");
        }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        public void Wire(IEngineModuleContext context) { }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        public void Validate()
        {
            ArgumentNullException.ThrowIfNull(Logger,   nameof(Logger));
            ArgumentNullException.ThrowIfNull(EventBus, nameof(EventBus));
            ArgumentNullException.ThrowIfNull(Time,     nameof(Time));
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        public void Activate(IEngineLoopBuilder loop) { }
    }
}
