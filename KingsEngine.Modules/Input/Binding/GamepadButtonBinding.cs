using TKingEngine.Abstractions.Input.Chord;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Gamepad;

namespace TKingEngine.Modules.Input.Binding
{
    public sealed class GamepadButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        public GamepadButton Button { get; }

        public GamepadButton[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public GamepadButtonBinding(GamepadButton button, params GamepadButton[] modifiers)
        {
            Button = button;
            Modifiers = modifiers;
        }

        // ════════════════════════════════════════════════════════════
        // OVERRIDE
        // ════════════════════════════════════════════════════════════
        public override bool IsPressed(InputAnalyzer analyzer)
            => analyzer.IsPressed(MainToken()) && ModifiersDown(analyzer);

        public override bool IsHeld(InputAnalyzer analyzer)
            => analyzer.IsDown(MainToken()) && ModifiersDown(analyzer);

        public override bool IsReleased(InputAnalyzer analyzer)
            => analyzer.IsPressed(MainToken()) && ModifiersDown(analyzer);

        public override string Serialize()
            => $"Gamepad:{string.Join("+", Modifiers.Append(Button))}";

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            return Modifiers.All(m =>
                analyzer.IsDown(new InputToken(InputDeviceType.Gamepad, (int)m)));
        }

        private InputToken MainToken()
            => new(InputDeviceType.Gamepad, (int)Button);
    }
}