using TKingEngine.Abstractions.Engine.Core.Time;

namespace TKingEngine.Core.Time
{
    /// <summary>
    ///     Unified engine time system providing both variable-step frame timing
    ///     and fixed-step simulation timing.
    /// </summary>
    /// <remarks>
    ///     The time manager combines frame-based delta time with a fixed timestep
    ///     simulation model and provides interpolation support for smooth rendering.
    ///     
    ///     ⚠️ Main-thread only.
    ///     Timing state is mutated by the engine loop during frame execution.
    /// </remarks>
    public sealed class TimeManager : ITime, IFixedTime
    {
        // ════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════
        // ═══ Maximum number of fixed simulation ticks allowed per frame to prevent performance spikes.
        private const int    MaxTicksPerFrame = 5;

        // ═══ Maximum delta time clamp to prevent instability after frame stalls or debugger pauses.
        private const double MaxDeltaTime = 0.25;

        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Accumulates unprocessed time between fixed-step ticks.
        private double accumulator;

        // ════════════════════════════════════════════════════════════
        // ITIME — VARIABLE STEP
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public double DeltaTime { get; private set; }

        /// <inheritdoc />
        public double UnscaledDeltaTime { get; private set; }

        /// <inheritdoc />
        public ulong  FrameCount { get; private set; }

        // ════════════════════════════════════════════════════════════
        // IFIXEDTIME — FIXED STEP
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Duration of one fixed simulation step in seconds.
        /// </summary>
        public double FixedDeltaTime { get; } = 1.0 / 60.0;


        /// <summary>
        ///     Total number of fixed-step ticks consumed since construction or the last <see cref="Reset"/>.
        /// </summary>
        public ulong  TickCount { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the time manager with an optional fixed tick rate.
        /// </summary>
        /// <param name="fixedDeltaTime">
        ///     Duration of one fixed simulation tick in seconds.
        ///     Defaults to <c>1/60</c> s (60 Hz).
        ///     Must be a positive, finite value.
        /// </param>
        public TimeManager(double fixedDeltaTime = 1.0 / 60.0)
        {
            FixedDeltaTime = fixedDeltaTime;
        }

        // ════════════════════════════════════════════════════════════
        // BEGIN FRAME
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Updates frame timing state using the raw platform delta time
        ///     and accumulates time for fixed-step simulation.
        /// </summary>
        /// <param name="rawDeltaTime">
        ///     Time elapsed since the previous frame in seconds.
        /// </param>
        public void BeginFrame(double rawDeltaTime)
        {
            rawDeltaTime = Math.Min(rawDeltaTime, MaxDeltaTime);

            UnscaledDeltaTime = rawDeltaTime;
            DeltaTime         = rawDeltaTime;

            FrameCount++;
            accumulator += rawDeltaTime;
        }

        // ════════════════════════════════════════════════════════════
        // CONSUME FIXED TICKS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Consumes accumulated time and returns the number of fixed simulation
        ///     steps that should be executed for the current frame.
        /// </summary>
        /// <returns>
        ///     Number of fixed-step ticks to process.
        /// </returns>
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

        // ════════════════════════════════════════════════════════════
        // INTERPOLATION ALPHA
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Returns interpolation factor used for rendering between fixed simulation steps.
        /// </summary>
        /// <returns>
        ///     Normalized interpolation value in the range [0, 1].
        /// </returns>
        public double GetInterpolationAlpha() => accumulator / FixedDeltaTime;

        // ════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resets all runtime timing counters and accumulators.
        /// </summary>
        /// <remarks>
        ///     Fixed timestep configuration remains unchanged.
        ///     Useful for scene transitions or deterministic resets.
        /// </remarks>
        public void Reset()
        {
            DeltaTime         = 0;
            UnscaledDeltaTime = 0;
            FrameCount        = 0;
            TickCount         = 0;
            accumulator       = 0;
        }
    }
}
