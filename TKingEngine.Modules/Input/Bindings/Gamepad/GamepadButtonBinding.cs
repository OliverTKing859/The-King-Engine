using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.Modules.Device.Type;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Chord;
using TKingEngine.Modules.Input.Token;

namespace TKingEngine.Modules.Input.Bindings.Gamepad
{
    /// <summary>
    ///     🧱 Concrete <b>gamepad button binding implementation</b> representing a primary gamepad button and optional modifier buttons.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="GamepadButtonBinding"/> maps digital controller actions to high-level binding evaluations via an <see cref="InputAnalyzer"/>.
    ///     </para>
    ///     <para>
    ///         Activation requires the primary button along with all required modifier buttons to be held simultaneously.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputBinding"/>
    ///         <seealso cref="GamepadButton"/>
    ///         <seealso cref="InputToken"/>
    ///     </para>
    /// </remarks>
    internal sealed class GamepadButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Gets the collection of modifier gamepad buttons required for activation.</summary>
        public GamepadButton[] Buttons { get; }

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
        ///     🐣 Initializes a new instance of the <see cref="GamepadButtonBinding"/> class.
        /// </summary>
        /// <param name="buttons">🎮 <i>Gamepad buttons that form the input chord.</i></param>
        public GamepadButtonBinding(
            InputActionType        triggerType,
            params GamepadButton[] buttons
            )
        {
            Buttons = Buttons ?? Array.Empty<GamepadButton>();

            var tokens = new InputToken[Buttons.Length];

            for (int i = 0; i < Buttons.Length; i++)
            {
                tokens[i] = new InputToken(
                    InputDeviceType.Gamepad,
                    (int)Buttons[i]
                );
            }

            Chord = new InputChord(
                triggerType,
                tokens
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT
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
            var sb = new System.Text.StringBuilder();

            sb.Append("Buttons:");

            for (int i = 0; i < Buttons.Length; i++)
            {
                sb.Append((int)Buttons[i]);

                if (i < Buttons.Length - 1)
                    sb.Append(',');
            }

            return sb.ToString();
        }
    }
}
