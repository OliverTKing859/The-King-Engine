using TKingEngine.Abstractions.Input.Enums.Gamepad;

namespace TKingEngine.Modules.Input.Binding
{
    public sealed class GamepadAxisBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        public GamepadAxis Axis { get; }
        public float Deadzone { get; init; } = InputConstants.DefaultDeadzone;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public GamepadAxisBinding(GamepadAxis axis)
        {
            Axis = axis;
        }

        // ════════════════════════════════════════════════════════════
        // OVERRIDE
        // ════════════════════════════════════════════════════════════
        public override bool IsPressed(InputAnalyzer analyzer)
            => MathF.Abs(GetAxis(analyzer)) > Deadzone;

        public override bool IsHeld(InputAnalyzer analyzer)
            => MathF.Abs(GetAxis(analyzer)) > Deadzone;

        public override bool IsReleased(InputAnalyzer analyzer)
            => MathF.Abs(GetAxis(analyzer)) <= Deadzone;

        public override float GetAxis(InputAnalyzer analyzer)
            => analyzer.GetAxis(Axis, Deadzone);

        public override string Serialize()
            => $"Axis:{Axis}";
    }
}