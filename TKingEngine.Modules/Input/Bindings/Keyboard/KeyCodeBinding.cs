using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.Modules.Device.Type;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Chord;
using TKingEngine.Modules.Input.Token;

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
    internal sealed class KeyCodeBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Gets the keyboard keys contained within this binding</summary>
        public KeyCode[] Keys { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override BindingKind Kind => BindingKind.Button;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="KeyCodeBinding"/> class.
        /// </summary>
        /// <param name="keys">⌨️ <i>Keyboard keys that form the input chord.</i></param>
        /// <param name="triggerType">🏷️ <i>Evaluation type applied to the primary key.</i></param>
        public KeyCodeBinding(
            InputActionType  triggerType,
            params KeyCode[] keys
            )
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
                Keys
            );
        }
    }
}
