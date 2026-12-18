using TKingEngine.Internal.Core.Time.Timing;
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
        private double _accumulator;
        private IEngineThreadingContext? _threading;
        private double _deltaTime;
        private double _unscaledDeltaTime;
        private double _totalTime;
        private ulong _updateSequence;
        private ulong _tickCount;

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
            get { _threading?.RequireRole(ThreadRole.Game); return _deltaTime; }
            private set => _deltaTime = value;
        }
        /// <inheritdoc />
        public double UnscaledDeltaTime
        {
            get { _threading?.RequireRole(ThreadRole.Game); return _unscaledDeltaTime; }
            private set => _unscaledDeltaTime = value;
        }
        /// <inheritdoc />
        public double TotalTime
        {
            get { _threading?.RequireRole(ThreadRole.Game); return _totalTime; }
            private set => _totalTime = value;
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
            get { _threading?.RequireRole(ThreadRole.Game); return _updateSequence; }
            private set => _updateSequence = value;
        }
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES — SIMULATION COUNTERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔢 Total number of fixed simulation ticks processed since the last reset.</summary>
        public ulong TickCount
        {
            get { _threading?.RequireRole(ThreadRole.Game); return _tickCount; }
            private set => _tickCount = value;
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
            => this._threading = threading ?? throw new ArgumentNullException(nameof(threading));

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
            _threading?.RequireRole(ThreadRole.Game);
            ArgumentOutOfRangeException.ThrowIfNegative(rawDeltaTime);

            if (double.IsNaN(rawDeltaTime) || double.IsInfinity(rawDeltaTime))
                throw new ArgumentOutOfRangeException(nameof(rawDeltaTime));

            rawDeltaTime = Math.Min(rawDeltaTime, MaxDeltaTime);

            UnscaledDeltaTime = rawDeltaTime;
            DeltaTime         = rawDeltaTime;
            TotalTime        += rawDeltaTime;

            UpdateSequence++;
            _accumulator += rawDeltaTime;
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
            _threading?.RequireRole(ThreadRole.Game);
            DeltaTime         = 0;
            UnscaledDeltaTime = 0;
            TotalTime         = 0;
            UpdateSequence    = 0;
            TickCount         = 0;
            _accumulator       = 0;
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
            _threading?.RequireRole(ThreadRole.Game);
            int ticks = 0;

            while (_accumulator >= FixedDeltaTime && ticks < MaxTicksPerFrame)
            {
                _accumulator -= FixedDeltaTime;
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
            _threading?.RequireRole(ThreadRole.Game);
            return _accumulator / FixedDeltaTime;
        }
    }
}
