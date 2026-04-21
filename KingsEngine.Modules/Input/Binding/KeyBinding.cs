using TKingEngine.Abstractions.Input.Chord;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Keyboard;

namespace TKingEngine.Modules.Input.Binding
{
    public sealed class KeyBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        public KeyCode Key { get; }
        public KeyCode[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public KeyBinding(KeyCode key, params KeyCode[] modifiers)
        {
            Key = key;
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
            => $"Key:{string.Join("+", Modifiers.Append(Key))}";

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            return Modifiers.All(m =>
                analyzer.IsDown(new InputToken(InputDeviceType.Keyboard, (int)m)));
        }

        private InputToken MainToken()
            => new(InputDeviceType.Keyboard, (int)Key);
    }
}