using TKingEngine.API.Core.Event;

using TKingEngine.Internal.Core.Time.Timing;

using TKingEngine.Core.Loop;

namespace TKingEngine.Core.Context
{
    /// <summary>
    ///     🧱 <b>Central runtime context container</b> aggregating shared engine-wide services required during <see cref="EngineLoop"/> execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Provides unified access to core runtime services used throughout the engine execution loop,
    ///         including event communication and frame timing.
    ///     </para>
    ///
    ///     <para>
    ///         🔗 The context aggregates existing subsystem instances and exposes them through their respective
    ///         service contracts without implementing or managing their underlying behavior.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Aggregated runtime services:</i>
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="Events"/></term>
    ///                 <description>🎆 <i>Provides access to the engine event bus.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Time"/></term>
    ///                 <description>⌛ <i>Provides variable-step timing information.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="FixedTime"/></term>
    ///                 <description>⏱️ <i>Provides fixed-step timing information.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="FrameTime"/></term>
    ///                 <description>⌛ <i>Provides sequential frame timing information.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref="EngineLoop"/>
    ///         <seealso cref="IEventBus"/>
    ///         <seealso cref="IVariableTime"/>
    ///         <seealso cref="IFixedTime"/>
    ///         <seealso cref="IFrameTime"/>
    ///     </para>
    /// </remarks>
    internal sealed class EngineContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SUBSYSTEMS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎆 Event bus service used for engine and runtime event communication.</summary>
        public IEventBus     Events    { get; }

        /// <summary>⌛ Variable-step timing service providing frame timing information.</summary>
        public IVariableTime Time      { get; }

        /// <summary>⏱️ Fixed-step timing service providing fixed-step execution timing.</summary>
        public IFixedTime    FixedTime { get; }

        /// <summary>⌛ Frame timing service providing sequential runtime frame information</summary>
        public IFrameTime    FrameTime { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="EngineContext"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         ⚙️ Aggregates the supplied runtime subsystem instances into a single context
        ///         accessible during <see cref="EngineLoop"/> execution.
        ///     </para>
        /// </remarks>
        /// <param name="events">🎆 <i>Event bus service used for event communication.</i></param>
        /// <param name="time">⌛ <i>Variable-step timing service.</i></param>
        /// <param name="fixedTime">⏱️ <i>Fixed-step timing service.</i></param>
        /// <param name="frameTime">⌛ <i>Frame timing service.</i></param>
        public EngineContext(
            IEventBus     events,
            IVariableTime time,
            IFixedTime    fixedTime,
            IFrameTime    frameTime
            )
        {
            Events    = events;
            Time      = time;
            FixedTime = fixedTime;
            FrameTime = frameTime;
        }
    }
}
