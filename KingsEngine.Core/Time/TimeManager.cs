using TKingEngine.Abstractions.Engine.Core.Time;

namespace TKingEngine.Core.Time
{
    public sealed class TimeManager : ITime, IFixedTime
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        public double FixedDeltaTime { get; } = 1.0 / 60.0;

        public double DeltaTime { get; private set; }
        public double UnscaledDeltaTime { get; private set; }

        public ulong FrameCount { get; private set; }
        public ulong TickCount { get; private set; }

        private double accumulator;

        private const int MaxTicksPerFrame = 5;

        private const double MaxDeltaTime = 0.25; // ═══ 250ms cap

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public TimeManager(double fixedDeltaTime = 1.0 / 60.0)
        {
            FixedDeltaTime = fixedDeltaTime;
        }

        // ════════════════════════════════════════════════════════════
        // CONSUME FIXED TICKS
        // ════════════════════════════════════════════════════════════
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
        // BEGIN FRAME
        // ════════════════════════════════════════════════════════════
        public void BeginFrame(double rawDeltaTime)
        {
            rawDeltaTime = Math.Min(rawDeltaTime, MaxDeltaTime);

            UnscaledDeltaTime = rawDeltaTime;
            DeltaTime = rawDeltaTime;

            FrameCount++;
            accumulator += rawDeltaTime;
        }

        // ════════════════════════════════════════════════════════════
        // INTERPOLATION ALPHA
        // ════════════════════════════════════════════════════════════
        public double GetInterpolationAlpha() => accumulator / FixedDeltaTime;

        // ════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════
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