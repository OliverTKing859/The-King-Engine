using TKingEngine.Abstractions.Core.Frame;
using TKingEngine.Abstractions.Core.Time;

namespace TKingEngine.Core.Frame
{
    /// <summary>
    ///     🧱 <b>Core frame lifecycle coordinator</b> responsible for creating immutable
    ///     <see cref="FrameContext"/> snapshots from the engine's runtime time systems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Combines frame timing, fixed-step interpolation, and frame identification
    ///         into a unified frame state representation used during the engine frame cycle.
    ///     </para>
    ///
    ///     <para>
    ///         The class does not perform time calculation, window management, or rendering.
    ///         It consumes data provided by the engine time abstractions and exposes a stable
    ///         frame snapshot for downstream systems.
    ///     </para>
    ///
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IEngineFrameCycle"/>
    ///         <seealso cref="ITime"/>
    ///         <seealso cref="IFixedTime"/>
    ///         <seealso cref="IFrameTime"/>
    ///         <seealso cref="FrameContext"/>
    ///     </para>
    /// </remarks>
    public sealed class EngineFrameCycle : IEngineFrameCycle
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌛ <i>Runtime variable frame time provider.</i></summary>
        private readonly ITime      time;
        /// <summary>⏱️ <i>Fixed-step simulation timing provider.</i></summary>
        private readonly IFixedTime fixedTime;
        /// <summary>⌛ <i>Frame identifier tracking provider.</i></summary>
        private readonly IFrameTime frameTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineFrameCycle"/> class
        ///     with the required runtime time providers.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Stores the injected time abstractions required to create consistent
        ///         <see cref="FrameContext"/> snapshots during frame initialization.
        ///     </para>
        ///
        ///     <para>
        ///         The provided services remain the single source of truth for frame timing,
        ///         fixed-step interpolation, and frame identification.
        ///     </para>
        /// </remarks>
        /// <param name="time">⌛ <i>Runtime time provider supplying variable frame timing information.</i></param>
        /// <param name="fixedTime">⏱️ <i>Fixed-step timing provider supplying simulation interpolation state.</i></param>
        /// <param name="frameTime">⌛ <i>Frame state provider supplying the current frame identifier.</i></param>
        public EngineFrameCycle(
            ITime      time,
            IFixedTime fixedTime,
            IFrameTime frameTime
            )
        {
            this.time      = time;
            this.fixedTime = fixedTime;
            this.frameTime = frameTime;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Measures elapsed real time since the last invocation, advances <see cref="frameId"/>, and returns a new <see cref="FrameContext"/>.
        /// </remarks>
        /// <returns>📋 Immutable state snapshot representing the initialized frame.</returns>
        public FrameContext BeginFrame()
        {
            return new FrameContext
            {
                FrameId   = frameTime.FrameID,
                DeltaTime = (float)time.DeltaTime,
                Alpha     = (float)fixedTime.GetInterpolationAlpha(),

                // ═══ Frame dimensions are provided by the window subsystem.
                // ═══ Rendering backends consume resize events independently.
                Width = 0,
                Height = 0
            };
        }

        /// <inheritdoc />
        /// <remarks>
        ///     Reserved for post-frame execution steps and resource recycling at the end of the render phase.
        /// </remarks>
        public void EndFrame()
        {
            // ═══ Reserved for future frame-end operations
        }
    }
}
