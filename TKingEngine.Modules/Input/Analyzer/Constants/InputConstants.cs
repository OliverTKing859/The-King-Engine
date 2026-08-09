namespace TKingEngine.Modules.Input.Analyzer.Constants
{
    /// <summary>
    ///     🧱 Central constants container for the input processing system.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="InputConstants"/> static class provides unified timing thresholds,
    ///         framerate protection limits, and analog stick parameters.
    ///     </para>
    ///     <para>
    ///         Centralizing these constants ensures deterministic behavior and consistency across
    ///         all input devices and binding evaluations within <see cref="Input"/>.
    ///     </para>
    /// </remarks>
    internal static class InputConstants
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Minimum hold duration required to qualify as a long press in seconds.</summary>
        internal const double LongPressThreshold = 0.5;

        /// <summary>⏱️ Maximum time window allowed between inputs to register a double press in seconds.</summary>
        internal const double DoublePressTime = 0.25;

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAMERATE & DELTA CLAMPING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Upper threshold for frame delta time passed into input evaluations in seconds.</summary>
        internal const double MaxDeltaTime = 0.05;

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Default radial deadzone threshold applied to analog stick inputs.</summary>
        internal const double DefaultDeadzone = 0.15;
    }
}
