using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.Modules.Device.Type;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Chord;
using TKingEngine.Modules.Input.Token;

namespace TKingEngine.Modules.Input.Bindings.Mouse
{
    /// <summary>
    ///     🧱 Concrete <b>mouse button binding implementation</b> representing a primary mouse button and optional modifier buttons.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="MouseButtonBinding"/> maps hardware mouse clicks to high-level action definitions using an <see cref="InputAnalyzer"/>.
    ///     </para>
    ///     <para>
    ///         Activation occurs when the primary mouse button and all associated modifier buttons are held concurrently.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputBinding"/>
    ///         <seealso cref="MouseButton"/>
    ///         <seealso cref="InputToken"/>
    ///     </para>
    /// </remarks>
    internal sealed class MouseButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Gets the collection of modifier mouse buttons required for activation.</summary>
        public MouseButton[] Buttons { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override BindingKind Kind
            => BindingKind.Button;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="MouseButtonBinding"/> class.
        /// </summary>
        /// <param name="button">🖱️ <i>Mouse buttons that form the input chord.</i></param>
        public MouseButtonBinding(
            InputActionType      triggerType,
            params MouseButton[] buttons
            )
        {
            Buttons = buttons ?? Array.Empty<MouseButton>();
            
            var tokens = new InputToken[Buttons.Length];

            for (int i = 0; i < Buttons.Length; i++)
            {
                tokens[i] = new InputToken(
                    InputDeviceType.Mouse,
                    (int)Buttons[i]
                );
            }

            Chord = new InputChord(
                triggerType,
                tokens
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsHeld(IInputAnalyzer analyzer)
            => analyzer.IsComboHeld(Chord);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsPressed(IInputAnalyzer analyzer)
            => analyzer.IsComboPressed(Chord);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsReleased(IInputAnalyzer analyzer)
            => analyzer.IsComboReleased(Chord);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsDoublePressed(IInputAnalyzer analyzer)
            => analyzer.IsComboDoublePressed(Chord);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsLongPressed(IInputAnalyzer analyzer)
            => analyzer.IsComboLongPressed(Chord);

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Serialize()
        {
            return string.Join(
                "+",
                Buttons
            );
        }
    }
}
