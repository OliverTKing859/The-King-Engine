namespace TKingEngine.Abstractions.Engine.Core.Time
{
    /// <summary>
    ///     Provides fixed-step simulation timing for deterministic engine systems.
    /// </summary>
    /// <remarks>
    ///     This interface separates simulation timing from rendering timing,
    ///     enabling stable and deterministic update behavior.
    /// </remarks>
    public interface IFixedTime
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Duration of a single fixed simulation step in seconds.
        /// </summary>
        double FixedDeltaTime { get; }

        // ════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Consumes accumulated time and returns number of simulation ticks to execute.
        /// </summary>
        int ConsumeFixedTicks();

        /// <summary>
        /// Returns interpolation factor for rendering between simulation steps.
        /// </summary>
        double GetInterpolationAlpha();
    }
}
