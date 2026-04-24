using TKingEngine.Abstractions.Engine.Core.Events;
using TKingEngine.Abstractions.Engine.Core.Services;
using TKingEngine.Abstractions.Engine.Core.Time;
using TKingEngine.Core.Window;

namespace TKingEngine.Core.Engine
{
    public sealed class EngineContext
    {
        // ════════════════════════════════════════════════════════════
        // ENGINE
        // ════════════════════════════════════════════════════════════
        public IEngineServices Services { get; }

        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        public IEventBus Events { get; }
        public ITime Time { get; }
        public IFixedTime FixedTime { get; }
        public WindowManager Window { get; }


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public EngineContext(
            IEngineServices services,
            IEventBus events,
            ITime time,
            IFixedTime fixedTime,
            WindowManager window
            )
        {
            Services = services;
            Events = events;
            Time = time;
            FixedTime = fixedTime;
            Window = window;
        }
    }
}