using TKingEngine.Core.Time.Timing;
using TKingEngine.Internal.Core.Time;

namespace TKingEngine.Core.Time
{
    /// <summary>
    ///     🧱 <b>Unified runtime time manager</b> driving variable frame timing, fixed-step tick accumulation, and sequence counting.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Combines variable delta measurements and deterministic fixed tick pacing:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="ITime"/></term>
    ///                 <description>⌛ <i>Provides variable frame deltas for visual rendering and unscaled measurements.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IFixedTime"/></term>
    ///                 <description>⏱️ <i>Accumulates real time into discrete simulation steps with clamped upper limits.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IFrameTime"/></term>
    ///                 <description>🕰️ <i>Advances the monotonic frame counter for pipeline indexing.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="ITimeUpdater"/></term>
    ///                 <description>⚙️ <i>Allows internal driver loops to feed raw platform timing measurements.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IEngineTime"/>
    ///         <seealso cref="ITimeUpdater"/>
    ///         <para>
    ///             <seealso cref="ITime"/>
    ///             <seealso cref="IFixedTime"/>
    ///             <seealso cref="IFrameTime"/>
    ///         </para>
    ///     </para>
    /// </remarks>
    internal sealed class EngineTimeManager :
        IEngineTime,
        ITimeUpdater
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ <i>Unprocessed residual real time accumulated for pending fixed-step simulation ticks.</i></summary>
        private double accumulator;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔢 <i>Maximum fixed simulation steps permitted per individual frame to prevent execution spiral-of-death.</i></summary>
        private const int    MaxTicksPerFrame = 5;
        /// <summary>⌛ <i>Upper ceiling clamping raw frame delta time to stabilize timing after stalls or debugger pauses.</i></summary>
        private const double MaxDeltaTime     = 0.25;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES — ITIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public double DeltaTime         { get; private set; }
        /// <inheritdoc />
        public double UnscaledDeltaTime { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES — IFIXEDTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public double FixedDeltaTime { get; } = 1.0 / 60.0;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES — IFRAMETIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ulong FrameID { get; private set; }
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔢 Monotonically increasing total count of fixed simulation ticks processed since startup or reset.</summary>
        public ulong  TickCount { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineTimeManager"/> class.
        /// </summary>
        /// <remarks>
        ///     Configures the deterministic fixed timestep duration used for tick accumulation.
        /// </remarks>
        /// <param name="fixedDeltaTime">⏱️ <i>Target fixed simulation step duration in seconds (defaults to 60 Hz).</i></param>
        public EngineTimeManager(double fixedDeltaTime = 1.0 / 60.0)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fixedDeltaTime);

            FixedDeltaTime = fixedDeltaTime;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BEGIN FRAME - ITIMEUPDATER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Clamps <paramref name="rawDeltaTime"/> to <see cref="MaxDeltaTime"/>, increments <see cref="FrameID"/>, and adds delta to the simulation tick accumulator.
        /// </remarks>
        public void BeginFrame(double rawDeltaTime)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(rawDeltaTime);

            rawDeltaTime = Math.Min(rawDeltaTime, MaxDeltaTime);

            UnscaledDeltaTime = rawDeltaTime;
            DeltaTime         = rawDeltaTime;

            FrameID++;
            accumulator += rawDeltaTime;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Resets frame indices, tick counts, and accumulators to zero while retaining <see cref="FixedDeltaTime"/> configuration.
        /// </remarks>
        public void Reset()
        {
            DeltaTime = 0;
            UnscaledDeltaTime = 0;
            FrameID = 0;
            TickCount = 0;
            accumulator = 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSUME FIXED TICKS — IFIXEDTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Drains <see cref="accumulator"/> in steps of <see cref="FixedDeltaTime"/> up to <see cref="MaxTicksPerFrame"/> times per invocation.
        /// </remarks>
        /// <returns>🔢 Number of fixed simulation steps to process in the current loop iteration.</returns>
        public int ConsumeFixedTicks()
        {
            int ticks = 0;

            while (accumulator >= FixedDeltaTime && ticks < MaxTicksPerFrame)
            {
                accumulator -= FixedDeltaTime;
                TickCount++;
                ticks++;
            }

            return ticks;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERPOLATION ALPHA
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Calculates the ratio of remaining accumulated time relative to <see cref="FixedDeltaTime"/>.
        /// </remarks>
        /// <returns>⏱️ Interpolation alpha factor normalized within the range [0, 1].</returns>
        public double GetInterpolationAlpha()
            => accumulator / FixedDeltaTime;
    }
}
