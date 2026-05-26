namespace TKingEngine.Abstractions.Engine.Core.Time
{
    /// <summary>
    ///     Provides variable-step timing information for the engine runtime.
    /// </summary>
    /// <remarks>
    ///     This interface represents the frame-based timing system used during
    ///     engine execution. It provides both scaled and unscaled delta time
    ///     values and tracks frame progression.
    /// </remarks>
    public interface ITime
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Scaled delta time for the current frame.
        /// </summary>
        double DeltaTime { get; }

        /// <summary>
        /// Unscaled real-world delta time for the current frame.
        /// </summary>
        double UnscaledDeltaTime { get; }

        /// <summary>
        /// Total number of frames processed since initialization.
        /// </summary>
        ulong FrameCount { get; }

        // ════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Advances the frame timing using raw platform delta time.
        /// </summary>
        void BeginFrame(double rawDeltaTime);
    }
}
