using TKingEngine.Abstractions.Engine.Core.Events;
using TKingEngine.Abstractions.Engine.Core.Time;
using TKingEngine.Core.Window;

namespace TKingEngine.Core.Engine
{
    public sealed class EngineContext
    {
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
            IEventBus events,
            ITime time,
            IFixedTime fixedTime,
            WindowManager window
            )
        {
            Events = events;
            Time = time;
            FixedTime = fixedTime;
            Window = window;
        }
    }
}