namespace TKingEngine.Abstractions.Engine.Core.Time
{
    public interface IFixedTime
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        double FixedDeltaTime { get; }

        int ConsumeFixedTicks();

        double GetInterpolationAlpha();
    }
}
