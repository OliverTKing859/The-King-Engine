namespace TKingEngine.Modules.Input.Constants
{
    /// <summary>
    ///     ⚙️ Provides shared constant values used throughout the
    ///     <see cref="TKingEngine.Modules.Input"/> system.
    /// </summary>
    /// <remarks>
    ///     This class centralizes gameplay-oriented input thresholds such as:
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>⏱️ Long press timing</description>
    ///         </item>
    ///         <item>
    ///             <description>⏱️ Double press timing windows</description>
    ///         </item>
    ///         <item>
    ///             <description>🎮 Analog deadzone filtering</description>
    ///         </item>
    ///     </list>
    ///
    ///     Keeping these values centralized ensures deterministic behavior
    ///     across all input devices and binding implementations.
    /// </remarks>
    internal static class InputConstants
    {
        // ════════════════════════════════════════════════════════════
        // TIMING
        // ════════════════════════════════════════════════════════════
        /// <summary>⏱️ Minimum hold duration required for a long press (seconds).</summary>
        public const float LongPressThreshold = 0.5f;

        /// <summary>⏱️ Maximum time window for detecting a double press (seconds).</summary>
        public const float DoublePressTime = 0.25f;

        // ════════════════════════════════════════════════════════════
        // FRAMERATE & DELTA CLAMPING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⏱️ Maximum allowed delta time passed into the input system (seconds).
        /// </summary>
        /// <remarks>
        ///     Protects time-based input logic against lag spikes.
        ///     Prevents inflated hold times and broken double-press detection.
        /// </remarks>
        public const float MaxDeltaTime = 0.05f;

        // ════════════════════════════════════════════════════════════
        // ANALOG INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>🎮 Default deadzone used for analog stick filtering.</summary>
        public const float DefaultDeadzone = 0.15f;
    }
}
