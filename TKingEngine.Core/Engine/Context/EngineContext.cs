using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Core.Time;
using TKingEngine.Core.Engine.Loop;
using TKingEngine.Core.Window;

namespace TKingEngine.Core.Engine.Context
{
    /// <summary>
    ///     Central runtime context that aggregates all engine-wide services
    ///     required during the execution of the <see cref="EngineLoop"/>.
    /// </summary>
    /// <remarks>
    ///     The context acts as a lightweight dependency container for runtime systems.
    ///     It does not manage lifetimes but provides access to shared engine services
    ///     such as time, events, and platform windowing.
    ///     
    ///     ⚠️ Main-thread only.
    ///     Coordinates the engine execution pipeline and lifecycle dispatch.
    /// </remarks>
    public sealed class EngineContext
    {
        // ════════════════════════════════════════════════════════════
        // SUBSYSTEMS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Publish/subscribe bus for engine-internal and game-level events.
        /// </summary>
        public IEventBus     Events { get; }

        /// <summary>
        ///     Frame timing: delta time, elapsed time, and frame count.
        ///     Updated at the start of every <see cref="EngineLoop"/> update tick.
        /// </summary>
        public ITime         Time { get; }

        /// <summary>
        ///     Fixed-step timing: accumulator, fixed delta, and interpolation alpha.
        ///     Drives the deterministic physics / simulation tick inside the loop.
        /// </summary>
        public IFixedTime    FixedTime { get; }

        /// <summary>
        ///     Window abstraction that exposes lifecycle events (<c>Loaded</c>, <c>Updated</c>,
        ///     <c>Rendered</c>, <c>OnResize</c>, <c>OnClose</c>) and window operations
        ///     such as <c>Center</c> and <c>Run</c>.
        /// </summary>
        public WindowManager Window { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises a new <see cref="EngineContext"/> with all required subsystems.
        /// </summary>
        /// <param name="services">Engine-wide service locator.</param>
        /// <param name="events">Publish/subscribe event bus.</param>
        /// <param name="time">Variable-step frame timing.</param>
        /// <param name="fixedTime">Fixed-step simulation timing.</param>
        /// <param name="window">Window and platform-event surface.</param>
        public EngineContext(
            IEventBus     events,
            ITime         time,
            IFixedTime    fixedTime,
            WindowManager window
            )
        {
            Events    = events;
            Time      = time;
            FixedTime = fixedTime;
            Window    = window;
        }
    }
}
