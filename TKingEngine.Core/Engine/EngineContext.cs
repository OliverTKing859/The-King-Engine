using TKingEngine.Abstractions.Core.Engine.Events;
using TKingEngine.Abstractions.Core.Engine.Services;
using TKingEngine.Abstractions.Core.Engine.Time;
using TKingEngine.Core.Window;

namespace TKingEngine.Core.Engine
{
    /// <summary>
    ///     Immutable runtime context that aggregates all cross-cutting engine services
    ///     and passes them into systems that participate in the <see cref="EngineLoop"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="EngineContext"/> is the single object threaded through the loop
    ///         and lifecycle — systems receive only what they need by accessing the
    ///         relevant property rather than the entire context.
    ///     </para>
    ///     <para>
    ///         The <see cref="Time"/> and <see cref="FixedTime"/> properties may reference
    ///         the same underlying object (e.g. <c>TimeManager</c> implementing both
    ///         <see cref="ITime"/> and <see cref="IFixedTime"/>); this is intentional.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Core</c>.
    ///         References <see cref="IEngineServices"/>, <see cref="IEventBus"/>,
    ///         <see cref="ITime"/>, <see cref="IFixedTime"/>, and <see cref="WindowManager"/>
    ///         from <c>TKingEngine.Abstractions</c> and <c>TKingEngine.Core</c>.
    ///     </para>
    /// </remarks>
    public sealed class EngineContext
    {
        // ════════════════════════════════════════════════════════════
        // ENGINE SERVICES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Type-keyed service locator for engine-wide singletons.
        ///     See <see cref="EngineServices"/>.
        /// </summary>
        public IEngineServices Services { get; }

        // ════════════════════════════════════════════════════════════
        // SUBSYSTEMS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Publish/subscribe bus for engine-internal and game-level events.
        /// </summary>
        public IEventBus Events { get; }

        /// <summary>
        ///     Frame timing: delta time, elapsed time, and frame count.
        ///     Updated at the start of every <see cref="EngineLoop"/> update tick.
        /// </summary>
        public ITime Time { get; }

        /// <summary>
        ///     Fixed-step timing: accumulator, fixed delta, and interpolation alpha.
        ///     Drives the deterministic physics / simulation tick inside the loop.
        /// </summary>
        public IFixedTime FixedTime { get; }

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
