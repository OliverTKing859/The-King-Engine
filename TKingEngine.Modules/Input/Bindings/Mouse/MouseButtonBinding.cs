using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Modules.Input.Device.Type;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Composition.Chord;
using TKingEngine.Modules.Input.Composition.Token;

namespace TKingEngine.Modules.Input.Bindings.Mouse
{
    /// <summary>
    ///     🧱 Concrete <b>mouse button binding</b> representing a mouse button input chord.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="MouseButtonBinding"/> stores the mouse buttons that form an
    ///         <see cref="InputChord"/> and evaluates the resulting combination through an
    ///         <see cref="IInputAnalyzer"/>.
    ///     </para>
    ///
    ///     <para>
    ///         The binding is evaluated as a <b>button binding</b> and supports the digital
    ///         states defined by the inherited <see cref="InputBinding"/> contract.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputBinding"/>
    ///         <seealso cref="MouseButton"/>
    ///         <seealso cref="InputChord"/>
    ///         <seealso cref="InputToken"/>
    ///     </para>
    /// </remarks>
    internal sealed class MouseButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Mouse buttons contained within this binding.</summary>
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
        ///     🐣 Initializes a new instance of the <see cref="MouseButtonBinding"/> class
        ///     from a mouse input chord.
        /// </summary>
        /// <param name="triggerType">🏷️ <i>Input action type used to evaluate the binding.</i></param>
        /// <param name="buttons">🖱️ <i>Mouse buttons that form the input chord.</i></param>
        public MouseButtonBinding(
            InputActionType      triggerType,
            params MouseButton[] buttons
            )
        {
            ArgumentNullException.ThrowIfNull(buttons);

            if (buttons.Length == 0)
                throw new ArgumentException(
                    "At least one keyboard key is required.",
                    nameof(buttons)
                );

            Buttons = buttons;
            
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
            => string.Join("+", Buttons);
    }
}
