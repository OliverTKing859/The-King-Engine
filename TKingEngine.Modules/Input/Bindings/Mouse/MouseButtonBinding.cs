using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

using TKingEngine.Composition.Input.Chord;
using TKingEngine.Composition.Input.Token;

using TKingEngine.Modules.Input.Analyzer;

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
    public sealed class MouseButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Cached input chord containing all mouse buttons tokens of this binding. 
        /// </summary>
        private readonly InputChord chord;

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override InputChord Chord => chord;

        /// <summary>🖱️ Gets the collection of modifier mouse buttons required for activation.</summary>
        public MouseButton[] Buttons { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="MouseButtonBinding"/> class.
        /// </summary>
        /// <param name="button">🖱️ <i>Mouse buttons that form the input chord.</i></param>
        public MouseButtonBinding(params MouseButton[] buttons)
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
