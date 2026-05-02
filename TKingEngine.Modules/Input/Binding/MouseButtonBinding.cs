using Abstractions.Input.Token;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;

namespace TKingEngine.Modules.Input.Binding
{
    public sealed class MouseButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        public MouseButton Button { get; }

        public MouseButton[] Modifiers { get; }


        private readonly InputToken mainToken;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public MouseButtonBinding(MouseButton button, params MouseButton[] modifiers)
        {
            Button = button;
            Modifiers = modifiers ?? Array.Empty<MouseButton>();

            mainToken = new InputToken(
                InputDeviceType.Keyboard,
                (int)button
            );
        }

        // ════════════════════════════════════════════════════════════
        // DIGITAL
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsHeld(InputAnalyzer analyzer)
            => analyzer.IsDown(mainToken) && ModifiersDown(analyzer);

        /// <inheritdoc />
        public override bool IsPressed(InputAnalyzer analyzer)
            => analyzer.IsPressed(mainToken) && ModifiersDown(analyzer);

        /// <inheritdoc />
        public override bool IsReleased(InputAnalyzer analyzer)
            => analyzer.IsReleased(mainToken) && ModifiersDown(analyzer);

        // ════════════════════════════════════════════════════════════
        // TIMING
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override float GetHoldTime(InputAnalyzer analyzer)
            => analyzer.GetHoldTime(mainToken);

        /// <inheritdoc />
        public override bool IsLongPressed(InputAnalyzer analyzer)
            => analyzer.IsLongPressed(mainToken);

        /// <inheritdoc />
        public override bool IsDoublePressed(InputAnalyzer analyzer)
            => analyzer.IsDoublePressed(mainToken);

        // ════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Serialize()
        {
            if (Modifiers.Length == 0)
                return $"Mouse:{(int)Button}";

            var sb = new System.Text.StringBuilder();

            sb.Append("Mouse:");
            sb.Append((int)Button);
            sb.Append("|Mods:");

            for (int i = 0; i < Modifiers.Length; i++)
            {
                sb.Append((int)Modifiers[i]);

                if (i < Modifiers.Length - 1)
                    sb.Append(',');
            }

            return sb.ToString();
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            for (int i = 0; i < Modifiers.Length; i++)
            {
                var m = Modifiers[i];

                if (!analyzer.IsDown(
                    new InputToken(InputDeviceType.Mouse, (int)m)))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
