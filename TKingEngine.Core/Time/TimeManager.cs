using TKingEngine.Abstractions.Core.Engine.Time;

namespace TKingEngine.Core.Time
{
    /// <summary>
    ///     Unified time authority for the engine runtime.
    ///     Implements both <see cref="ITime"/> (variable-step frame timing) and
    ///     <see cref="IFixedTime"/> (fixed-step simulation timing) so a single instance
    ///     can be passed to <see cref="TKingEngine.Core.Engine.EngineContext"/> in both roles.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <b>Variable step</b> — <see cref="BeginFrame"/> is called once per platform frame.
    ///         It clamps the raw delta to <c>250 ms</c> to prevent the "spiral of death" that
    ///         occurs when the simulation falls badly behind (e.g. after a debugger breakpoint).
    ///     </para>
    ///     <para>
    ///         <b>Fixed step</b> — <see cref="ConsumeFixedTicks"/> drains the internal accumulator
    ///         and returns the number of simulation ticks to execute this frame.
    ///         A hard cap of <c>5</c> ticks per frame prevents runaway catch-up work.
    ///     </para>
    ///     <para>
    ///         <b>Interpolation</b> — <see cref="GetInterpolationAlpha"/> returns the normalised
    ///         remainder of the accumulator, used by renderers to sub-step–smooth visual state
    ///         between the last two simulation ticks.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Core</c>.
    ///         Depends only on interfaces from <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public sealed class TimeManager : ITime, IFixedTime
    {
        // ════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════
        // ═══ Maximum number of fixed ticks consumed in a single frame — prevents runaway catch-up.
        private const int MaxTicksPerFrame = 5;

        // ═══ 250 ms cap: clamps extreme deltas caused by breakpoints or system stalls.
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
        public ulong FrameCount { get; private set; }

        // ════════════════════════════════════════════════════════════
        // IFIXEDTIME — FIXED STEP
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public double FixedDeltaTime { get; } = 1.0 / 60.0;


        /// <summary>
        ///     Total number of fixed-step ticks consumed since construction or the last <see cref="Reset"/>.
        /// </summary>
        public ulong TickCount { get; private set; }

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
        /// <inheritdoc />
        public void BeginFrame(double rawDeltaTime)
        {
            rawDeltaTime = Math.Min(rawDeltaTime, MaxDeltaTime);

            UnscaledDeltaTime = rawDeltaTime;
            DeltaTime = rawDeltaTime;

            FrameCount++;
            accumulator += rawDeltaTime;
        }

        // ════════════════════════════════════════════════════════════
        // CONSUME FIXED TICKS
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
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
        /// <inheritdoc />
        public double GetInterpolationAlpha() => accumulator / FixedDeltaTime;

        // ════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resets all counters and the accumulator to their initial state.
        ///     Useful for scene transitions or deterministic replay.
        /// </summary>
        /// <remarks>
        ///     <see cref="FixedDeltaTime"/> is immutable and is not affected by this call.
        /// </remarks>
        public void Reset()
        {
            DeltaTime = 0;
            UnscaledDeltaTime = 0;
            FrameCount = 0;
            TickCount = 0;
            accumulator = 0;
        }
    }
}
