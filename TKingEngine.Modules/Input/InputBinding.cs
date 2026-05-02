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
        public abstract bool IsHeld(InputAnalyzer analyzer);

        public abstract bool IsPressed(InputAnalyzer analyzer);

        public abstract bool IsReleased(InputAnalyzer analyzer);


        // ════════════════════════════════════════════════════════════
        public abstract float GetHoldTime(InputAnalyzer analyzer);

        public abstract bool IsLongPressed(InputAnalyzer analyzer);

        public abstract bool IsDoublePressed(InputAnalyzer analyzer);


        // ════════════════════════════════════════════════════════════
        public virtual float GetAxis(InputAnalyzer analyzer)
            => 0f;

        // ════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════
        public abstract string Serialize();
    }
}