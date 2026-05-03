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
        /// Default analog deadzone used to filter small hardware noise
        /// from gamepad sticks and triggers.
        /// </summary>
        /// <remarks>
        /// Any analog input value with an absolute magnitude below this
        /// threshold will be treated as zero.
        /// </remarks>
        public const float DefaultDeadzone = 0.15f;

        /// <summary>
        /// Maximum allowed time window (in seconds) between two presses
        /// for an input to be recognized as a double press.
        /// </summary>
        public const float DoublePressTime = 0.25f;

        /// <summary>
        /// Default frame window used for double press detection.
        /// </summary>
        /// <remarks>
        /// Primarily used as a fallback or reference value for systems
        /// that rely on frame-based timing instead of delta-time.
        /// </remarks>
        public const int DoublePressFrameWindow = 10;

        // ════════════════════════════════════════════════════════════
        // ANALOG INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Reference framerate used for timing normalization.
        /// </summary>
        /// <remarks>
        /// Helps maintain consistent timing behavior across different
        /// framerates and hardware configurations.
        /// </remarks>
        public const int RefereceFps = 60;
    }
}
