using TKingEngine.Core.Time.Timing;
using TKingEngine.Internal.Core.Time;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Modules.Time.State
{
    /// <summary>
    ///     🧱 <b>Unified runtime time state</b> providing variable frame timing,
    ///     fixed-step simulation timing, and monotonic frame and tick tracking.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Implements the unified <see cref="IEngineTime"/> contract and
    ///         <see cref="ITimeUpdater"/> interface, combining the runtime timing
    ///         domains required by the engine execution loop.
    ///     </para>
    ///
    ///     <para>
    ///         The manager maintains the current variable frame delta,
    ///         accumulates elapsed time for fixed-step simulation, and advances
    ///         frame and simulation tick counters during frame processing.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IEngineTime"/>
    ///         <seealso cref="ITimeUpdater"/>
    ///         <seealso cref="ITime"/>
    ///         <seealso cref="IFixedTime"/>
    ///         <seealso cref="IFrameTime"/>
    ///     </para>
    /// </remarks>
    internal sealed class TimeState :
        IEngineTime,
        ITimeUpdater
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ <i>Accumulated elapsed time remaining for fixed-step simulation processing.</i></summary>
        private double accumulator;
        private IEngineThreadingContext? threading;
        private double deltaTime;
        private double unscaledDeltaTime;
        private double totalTime;
        private ulong updateSequence;
        private ulong tickCount;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔢 <i>Maximum number of fixed simulation ticks processed during a single frame.</i></summary>
        private const int    MaxTicksPerFrame = 5;
        /// <summary>⌛ <i>Maximum frame delta time accepted by the runtime timing system.</i></summary>
        private const double MaxDeltaTime     = 0.25;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES — ITIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public double DeltaTime
        {
            get { threading?.RequireRole(ThreadRole.Game); return deltaTime; }
            private set => deltaTime = value;
        }
        /// <inheritdoc />
        public double UnscaledDeltaTime
        {
            get { threading?.RequireRole(ThreadRole.Game); return unscaledDeltaTime; }
            private set => unscaledDeltaTime = value;
        }
        /// <inheritdoc />
        public double TotalTime
        {
            get { threading?.RequireRole(ThreadRole.Game); return totalTime; }
            private set => totalTime = value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES — IFIXEDTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public double FixedDeltaTime { get; } = 1.0 / 60.0;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES — IFRAMETIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ulong UpdateSequence
        {
            get { threading?.RequireRole(ThreadRole.Game); return updateSequence; }
            private set => updateSequence = value;
        }
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES — SIMULATION COUNTERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔢 Total number of fixed simulation ticks processed since the last reset.</summary>
        public ulong TickCount
        {
            get { threading?.RequireRole(ThreadRole.Game); return tickCount; }
            private set => tickCount = value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="TimeState"/> class.
        /// </summary>
        /// <remarks>
        ///     Configures the fixed simulation timestep used for deterministic
        ///     fixed-step tick accumulation.
        /// </remarks>
        /// <param name="fixedDeltaTime">
        ///     ⏱️ <i>Duration of a single fixed simulation step in seconds.</i>
        /// </param>
        public TimeState(double fixedDeltaTime = 1.0 / 60.0)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fixedDeltaTime);

            if (double.IsNaN(fixedDeltaTime) || double.IsInfinity(fixedDeltaTime))
                throw new ArgumentOutOfRangeException(nameof(fixedDeltaTime));

            FixedDeltaTime = fixedDeltaTime;
        }

        internal void BindThreadingContext(IEngineThreadingContext threading)
            => this.threading = threading ?? throw new ArgumentNullException(nameof(threading));

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME TIMING AND FIXED-STEP ACCUMULATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Clamps the supplied frame delta to <see cref="MaxDeltaTime"/>,
        ///     updates the current variable timing values, advances
        ///     <see cref="UpdateSequence"/>, and adds the elapsed time to the fixed-step accumulator.
        /// </remarks>
        public void BeginFrame(double rawDeltaTime)
        {
            threading?.RequireRole(ThreadRole.Game);
            ArgumentOutOfRangeException.ThrowIfNegative(rawDeltaTime);

            if (double.IsNaN(rawDeltaTime) || double.IsInfinity(rawDeltaTime))
                throw new ArgumentOutOfRangeException(nameof(rawDeltaTime));

            rawDeltaTime = Math.Min(rawDeltaTime, MaxDeltaTime);

            UnscaledDeltaTime = rawDeltaTime;
            DeltaTime         = rawDeltaTime;
            TotalTime        += rawDeltaTime;

            UpdateSequence++;
            accumulator += rawDeltaTime;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TIME STATE RESET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Resets the current frame timing state, frame identifier,
        ///     processed tick count, and accumulated fixed-step time.
        ///     The configured <see cref="FixedDeltaTime"/> remains unchanged.
        /// </remarks>
        public void Reset()
        {
            threading?.RequireRole(ThreadRole.Game);
            DeltaTime         = 0;
            UnscaledDeltaTime = 0;
            TotalTime         = 0;
            UpdateSequence    = 0;
            TickCount         = 0;
            accumulator       = 0;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FIXED-STEP TICK CONSUMPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Consumes accumulated runtime time in increments of
        ///     <see cref="FixedDeltaTime"/> until the available time is exhausted
        ///     or <see cref="MaxTicksPerFrame"/> has been reached.
        /// </remarks>
        /// <returns>
        ///     🔢 <i>Number of fixed simulation ticks available for processing.</i>
        /// </returns>
        public int ConsumeFixedTicks()
        {
            threading?.RequireRole(ThreadRole.Game);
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
        // FIXED-STEP INTERPOLATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Determines the remaining accumulated simulation time relative to
        ///     the configured <see cref="FixedDeltaTime"/>.
        /// </remarks>
        /// <returns>
        ///     ⏱️ <i>Normalized interpolation factor representing the remaining fixed-step fraction.</i>
        /// </returns>
        public double GetInterpolationAlpha()
        {
            threading?.RequireRole(ThreadRole.Game);
            return accumulator / FixedDeltaTime;
        }
    }
}
