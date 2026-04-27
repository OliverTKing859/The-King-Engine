using TKingEngine.Abstractions.Input.Enums.Gamepad;

namespace TKingEngine.Modules.Input.Binding
{
    /// <summary>
    /// Represents an analog gamepad axis binding (e.g. thumbsticks or triggers).
    /// </summary>
    /// <remarks>
    /// Axis bindings differ from button bindings in that they provide continuous values
    /// instead of discrete states. Pressed/Held/Released semantics are derived from
    /// deadzone thresholds.
    /// </remarks>
    public sealed class GamepadAxisBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Target axis of the binding.
        /// </summary>
        public GamepadAxis Axis { get; }

        /// <summary>
        /// Deadzone threshold used to filter small analog noise.
        /// </summary>
        public float Deadzone { get; init; } = InputConstants.DefaultDeadzone;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new axis binding.
        /// </summary>
        /// <param name="axis">Target axis.</param>
        public GamepadAxisBinding(GamepadAxis axis)
        {
            Axis = axis;
        }

        // ════════════════════════════════════════════════════════════
        // OVERRIDE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsPressed(InputAnalyzer analyzer)
            => MathF.Abs(GetAxis(analyzer)) > Deadzone;

        /// <inheritdoc />
        public override bool IsHeld(InputAnalyzer analyzer)
            => MathF.Abs(GetAxis(analyzer)) > Deadzone;

        /// <inheritdoc />
        public override bool IsReleased(InputAnalyzer analyzer)
            => MathF.Abs(GetAxis(analyzer)) <= Deadzone;

        /// <inheritdoc />
        public override float GetAxis(InputAnalyzer analyzer)
            => analyzer.GetAxis(Axis, Deadzone);

        /// <inheritdoc />
        public override string Serialize()
            => $"Axis:{Axis}";
    }
}
