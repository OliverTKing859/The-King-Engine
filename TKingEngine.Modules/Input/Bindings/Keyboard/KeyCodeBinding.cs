using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

using TKingEngine.Composition.Input.Token;
using TKingEngine.Composition.Input.Chord;

using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Bindings.Keyboard
{
    /// <summary>
    ///     🧱 Concrete <b>keyboard binding implementation</b> representing a primary key combined with optional modifier keys.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="KeyCodeBinding"/> translates low-level keyboard inputs into high-level binding evaluations via an <see cref="InputAnalyzer"/>.
    ///     </para>
    ///     <para>
    ///         Activation requires both the primary key and all specified modifier keys to be active simultaneously.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputBinding"/>
    ///         <seealso cref="KeyCode"/>
    ///         <seealso cref="InputToken"/>
    ///     </para>
    /// </remarks>
    public sealed class KeyCodeBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Cached input chord containing all keyboard tokens of this binding. 
        /// </summary>
        private readonly InputChord chord;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override InputChord Chord => chord;

        /// <summary>⌨️ Gets the keyboard keys contained within this binding</summary>
        public KeyCode[] Keys { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="KeyCodeBinding"/> class.
        /// </summary>
        /// <param name="keys">⌨️ <i>Keyboard keys that form the input chord.</i></param>
        public KeyCodeBinding(params KeyCode[] keys)
        {
            Keys = keys ?? Array.Empty<KeyCode>();

            var tokens = new InputToken[Keys.Length];

            for (int i = 0; i < Keys.Length; i++)
            {
                tokens[i] = new InputToken(
                    InputDeviceType.Keyboard,
                    (int)Keys[i]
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
            => analyzer.IsComboHeld(chord) == true;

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

            sb.Append("Keys:");

            for (int i = 0; i < Keys.Length; i++)
            {
                sb.Append((int)Keys[i]);

                if (i < Keys.Length - 1)
                    sb.Append(',');
            }

            return sb.ToString();
        }
    }
}
