using TKingEngine.Abstractions.Input.Chord;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Gamepad;

namespace TKingEngine.Modules.Input.Binding
{
    /// <summary>
    /// Represents a gamepad button binding with a primary button and optional modifier buttons.
    /// </summary>
    /// <remarks>
    /// Part of the Input Binding System inside <see cref="TKingEngine.Modules.Input.Binding"/>.
    /// This binding allows high-level evaluation of gamepad input via <see cref="InputAnalyzer"/>.
    /// </remarks>
    public sealed class GamepadButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Primary gamepad button of this binding.
        /// </summary>
        public GamepadButton Button { get; }

        /// <summary>
        /// Optional modifier buttons required to activate this binding.
        /// </summary>
        public GamepadButton[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new gamepad button binding.
        /// </summary>
        /// <param name="button">Primary button.</param>
        /// <param name="modifiers">Optional modifier buttons.</param>
        public GamepadButtonBinding(GamepadButton button, params GamepadButton[] modifiers)
        {
            Button = button;
            Modifiers = modifiers;
        }

        // ════════════════════════════════════════════════════════════
        // OVERRIDE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsPressed(InputAnalyzer analyzer)
            => analyzer.IsPressed(MainToken()) && ModifiersDown(analyzer);

        /// <inheritdoc />
        public override bool IsHeld(InputAnalyzer analyzer)
            => analyzer.IsDown(MainToken()) && ModifiersDown(analyzer);

        /// <inheritdoc />
        public override bool IsReleased(InputAnalyzer analyzer)
            => analyzer.IsPressed(MainToken()) && ModifiersDown(analyzer);

        /// <inheritdoc />
        public override string Serialize()
            => $"Gamepad:{string.Join("+", Modifiers.Append(Button))}";

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks whether all modifier buttons are currently held down.
        /// </summary>
        /// <param name="analyzer">The <see cref="InputAnalyzer"/> instance.</param>
        /// <returns><c>true</c> if all modifiers are pressed; otherwise, <c>false</c>.</returns>
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            return Modifiers.All(m =>
                analyzer.IsDown(new InputToken(InputDeviceType.Gamepad, (int)m)));
        }

        /// <summary>
        /// Builds the primary input token for this binding.
        /// </summary>
        /// <returns>The <see cref="InputToken"/> for the main gamepad button.</returns>
        private InputToken MainToken()
            => new(InputDeviceType.Gamepad, (int)Button);
    }
}
