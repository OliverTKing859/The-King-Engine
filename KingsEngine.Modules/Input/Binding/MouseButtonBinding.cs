using TKingEngine.Abstractions.Input.Chord;
using TKingEngine.Abstractions.Input.Enums.Devices;
using TKingEngine.Abstractions.Input.Enums.Mouse;

namespace TKingEngine.Modules.Input.Binding
{
    /// <summary>
    /// Represents a mouse button binding consisting of a primary button
    /// and optional modifier buttons.
    /// </summary>
    /// <remarks>
    /// Part of the Input Binding System inside <see cref="TKingEngine.Modules.Input.Binding"/>.
    /// This binding allows high-level evaluation of mouse input via <see cref="InputAnalyzer"/>.
    /// </remarks>
    public sealed class MouseButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Primary mouse button of this binding.
        /// </summary>
        public MouseButton Button { get; }

        /// <summary>
        /// Optional modifier mouse buttons.
        /// </summary>
        public MouseButton[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="MouseButtonBinding"/> class.
        /// </summary>
        /// <param name="button">The primary mouse button for this binding.</param>
        /// <param name="modifiers">The modifier mouse buttons that must be pressed simultaneously with the primary button.</param>
        public MouseButtonBinding(MouseButton button, params MouseButton[] modifiers)
        {
            Button = button;
            Modifiers = modifiers;
        }

        // ════════════════════════════════════════════════════════════
        // INPUT EVALUATION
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
            => $"Mouse:{string.Join("+", Modifiers.Append(Button))}";

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks if all modifier buttons are currently pressed.
        /// </summary>
        /// <param name="analyzer">The input analyzer to check the state of the input.</param>
        /// <returns><c>true</c> if all modifiers are pressed; otherwise, <c>false</c>.</returns>
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            return Modifiers.All(m =>
                analyzer.IsDown(new InputToken(InputDeviceType.Mouse, (int)m)));
        }

        /// <summary>
        /// Creates an <see cref="InputToken"/> representing the main mouse button for this binding.
        /// </summary>
        /// <returns>The <see cref="InputToken"/> for the main mouse button.</returns>
        private InputToken MainToken()
            => new(InputDeviceType.Mouse, (int)Button);
    }
}
