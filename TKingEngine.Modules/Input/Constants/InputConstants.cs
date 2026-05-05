namespace TKingEngine.Modules.Input.Constants
{
    /// <summary>
    /// Provides shared constant values used throughout the
    /// <see cref="TKingEngine.Modules.Input"/> system.
    /// </summary>
    /// <remarks>
    /// This class centralizes gameplay-oriented input thresholds such as:
    /// <list type="bullet">
    /// <item>
    /// <description>Long press timing</description>
    /// </item>
    /// <item>
    /// <description>Double press timing windows</description>
    /// </item>
    /// <item>
    /// <description>Analog deadzone filtering</description>
    /// </item>
    /// </list>
    ///
    /// Keeping these values centralized ensures deterministic behavior
    /// across all input devices and binding implementations.
    /// </remarks>
    public static class InputConstants
    {
        // ════════════════════════════════════════════════════════════
        // TIMING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Minimum hold duration (in seconds) required for an input
        /// to be considered a long press.
        /// </summary>
        public const float LongPressThreshold = 0.5f;

        /// <summary>
        /// Maximum allowed time window (in seconds) between two presses
        /// for an input to be recognized as a double press.
        /// </summary>
        public const float DoublePressTime = 0.25f;

        // ════════════════════════════════════════════════════════════
        // FRAMERATE & DELTA CLAMPING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Reference framerate used for timing normalization.
        /// </summary>
        /// <remarks>
        /// Helps maintain consistent timing behavior across different
        /// framerates and hardware configurations.
        /// </remarks>
        public const int ReferenceFps = 60;

        /// <summary>
        /// Maximum allowed delta time (in seconds) passed into the input analyzer.
        /// Derived from <see cref="ReferenceFps"/> to stay conceptually consistent.
        /// </summary>
        /// <remarks>
        /// Protects all time-based input logic (hold times, double press windows)
        /// against lag spikes. Any frame longer than this threshold is clamped,
        /// preventing false long-press triggers and missed double-press windows.
        ///
        /// Example: a 2-second freeze would otherwise accumulate 2s of hold time
        /// and blow past the 0.25s double-press window entirely.
        /// </remarks>
        public const float MaxDeltaTime = 1f / ReferenceFps; // ≈ 0.01667s

        // ════════════════════════════════════════════════════════════
        // ANALOG INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Default analog deadzone used to filter small hardware noise
        /// from gamepad sticks and triggers.
        /// </summary>
        /// <remarks>
        /// Any analog input value with an absolute magnitude below this
        /// threshold will be treated as zero.
        /// </remarks>
        public const float DefaultDeadzone = 0.15f;
    }
}
