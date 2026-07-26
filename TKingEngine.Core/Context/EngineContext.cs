using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Core.Time;

using TKingEngine.Core.Loop;

namespace TKingEngine.Core.Context
{
    /// <summary>
    ///     🧱 <b>Central runtime context container</b> aggregating shared engine-wide services required during <see cref="EngineLoop"/> execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>engine context</b> acts as a lightweight dependency aggregation object passed across loop phases
    ///         to provide unified access to core subsystems such as event routing and frame timing services.
    ///     </para>
    ///     <para>
    ///         It does not own or manage object lifetimes directly, but serves as a central access point
    ///         for runtime services during execution pipeline steps.
    ///     </para>
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref="EngineLoop"/>
    ///         <seealso cref="IEventBus"/>
    ///         <seealso cref="ITime"/>
    ///         <seealso cref="IFixedTime"/>
    ///         <seealso cref="IFrameTime"/>
    ///     </para>
    /// </remarks>
    public sealed class EngineContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SUBSYSTEMS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎆 Publish/subscribe event bus instance handling engine and runtime communication.</summary>
        public IEventBus  Events    { get; }

        /// <summary>⌛ Variable-step timing provider exposing scaled and unscaled frame delta values.</summary>
        public ITime      Time      { get; }

        /// <summary>⏱️ Fixed-step timing provider driving deterministic simulation and physics updates.</summary>
        public IFixedTime FixedTime { get; }

        /// <summary>⌛ Sequential frame identification provider tracking runtime frame indices.</summary>
        public IFrameTime FrameTime { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineContext"/> class with all aggregated runtime subsystem instances.
        /// </summary>
        /// <param name="events">🎆 <i>Event bus service handling event subscriptions and dispatching.</i></param>
        /// <param name="time">⌛ <i>Variable-step frame timing service.</i></param>
        /// <param name="fixedTime">⏱️ <i>Fixed-step simulation timing service.</i></param>
        /// <param name="frameTime">⌛ <i>Frame time measurement and metrics service.</i></param>
        public EngineContext(
            IEventBus  events,
            ITime      time,
            IFixedTime fixedTime,
            IFrameTime frameTime
            )
        {
            Events    = events;
            Time      = time;
            FixedTime = fixedTime;
            FrameTime = frameTime;
        }
    }
}
