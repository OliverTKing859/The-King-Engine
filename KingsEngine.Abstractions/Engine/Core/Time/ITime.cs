namespace TKingEngine.Abstractions.Engine.Core.Time
{
    public interface ITime
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        double DeltaTime { get; }
        double UnscaledDeltaTime { get; }

        ulong FrameCount { get; }
        void BeginFrame(double rawDeltaTime);
    }
}
