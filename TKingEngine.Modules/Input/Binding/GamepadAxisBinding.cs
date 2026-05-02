using TKingEngine.Abstractions.Input.Enums.Gamepad;

namespace TKingEngine.Modules.Input.Binding
{
    public sealed class GamepadAxisBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        public GamepadAxis Axis { get; }

        public float Deadzone { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public GamepadAxisBinding(GamepadAxis axis, float deadzone = InputConstants.DefaultDeadzone)
        {
            Axis = axis;
            Deadzone = deadzone;
        }

        // ════════════════════════════════════════════════════════════
        // DIGITAL
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsHeld(InputAnalyzer analyzer)
            => false;

        /// <inheritdoc />
        public override bool IsPressed(InputAnalyzer analyzer)
            => false;

        /// <inheritdoc />
        public override bool IsReleased(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════
        // ANALOG CORE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override float GetAxis(InputAnalyzer analyzer)
            => analyzer.GetAxis(Axis, Deadzone);

        // ════════════════════════════════════════════════════════════
        // TIMING (not meaningful for raw axis)
        // ════════════════════════════════════════════════════════════
        public override float GetHoldTime(InputAnalyzer analyzer)
            => 0f;

        public override bool IsLongPressed(InputAnalyzer analyzer)
            => false;

        public override bool IsDoublePressed(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Serialize()
            => $"Axis:{Axis}";
    }
}
