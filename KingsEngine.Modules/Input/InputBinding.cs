namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// Base abstraction for all input bindings within the Input Module.
    /// Defines a unified contract for evaluating input state across different device types
    /// such as keyboard, mouse, and gamepad.
    /// </summary>
    /// <remarks>
    /// This class is part of the high-level input mapping system in
    /// <see cref="TKingEngine.Modules.Input"/>.
    /// It is designed to be extended by concrete bindings such as keyboard, mouse,
    /// and gamepad implementations.
    /// </remarks>
    public abstract class InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // INPUT EVALUATION CONTRACT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Returns true if the binding was triggered in the current frame (rising edge).
        /// </summary>
        /// <param name="analyzer">Input evaluation system.</param>
        /// <returns>True if input was just pressed.</returns>
        public abstract bool IsPressed(InputAnalyzer analyzer);

        /// <summary>
        /// Returns true if the binding is currently held down.
        /// </summary>
        /// <param name="analyzer">Input evaluation system.</param>
        /// <returns>True if input is continuously active.</returns>
        public abstract bool IsHeld(InputAnalyzer analyzer);

        /// <summary>
        /// Returns true if the binding was released in the current frame (falling edge).
        /// </summary>
        /// <param name="analyzer">Input evaluation system.</param>
        /// <returns>True if input was just released.</returns>
        public abstract bool IsReleased(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════
        // OPTIONAL AXIS SUPPORT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Returns an analog axis value for this binding.
        /// Default implementation returns 0 for non-axis bindings.
        /// </summary>
        /// <param name="analyzer">Input evaluation system.</param>
        /// <returns>Normalized axis value in range [-1, 1].</returns>
        public virtual float GetAxis(InputAnalyzer analyzer) => 0f;

        // ════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Serializes this binding into a persistent string representation.
        /// Used for input remapping, save systems, and debugging tools.
        /// </summary>
        /// <returns>Serialized binding string.</returns>
        public abstract string Serialize();
    }
}