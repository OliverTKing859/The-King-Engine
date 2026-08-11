using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;
using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Composition.Input.Chord;
using TKingEngine.Composition.Input.Token;
using TKingEngine.Modules.Input.Analyzer;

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
    public sealed class GamepadButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Cached input chord containing all gamepad tokens of this binding. 
        /// </summary>
        private readonly InputChord chord;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override InputChord Chord => chord;

        /// <summary>🎮 Gets the collection of modifier gamepad buttons required for activation.</summary>
        public GamepadButton[] Buttons { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadButtonBinding"/> class.
        /// </summary>
        /// <param name="buttons">🎮 <i>Gamepad buttons that form the input chord.</i></param>
        public GamepadButtonBinding(params GamepadButton[] buttons)
        {
            Buttons = buttons ?? Array.Empty<GamepadButton>();

            var tokens = new InputToken[Buttons.Length];

            for (int i = 0; i < Buttons.Length; i++)
            {
                tokens[i] = new InputToken(
                    InputDeviceType.Gamepad,
                    (int)Buttons[i]
                );
            }

            chord = new InputChord(tokens);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override BindingKind Kind
            => BindingKind.Button;

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsHeld(InputAnalyzer analyzer)
            => analyzer.IsComboHeld(chord);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsPressed(InputAnalyzer analyzer)
            => analyzer.IsComboPressed(chord);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsReleased(InputAnalyzer analyzer)
            => analyzer.IsComboHeld(chord) == false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsLongPressed(InputAnalyzer analyzer)
            => analyzer.IsLongPressed(chord);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsDoublePressed(InputAnalyzer analyzer)
            => analyzer.IsDoublePressed(chord);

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
