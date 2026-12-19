using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Keyboard;

using TKingEngine.Modules.Input.Device.Type;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Composition.Chord;
using TKingEngine.Modules.Input.Composition.Token;

namespace TKingEngine.Modules.Input.Bindings.Keyboard
{
    /// <summary>
    ///     🧱 Concrete <b>keyboard binding</b> representing a primary key with optional modifier keys.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="KeyCodeBinding"/> stores the keyboard keys that form an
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
    ///         <seealso cref="KeyCode"/>
    ///         <seealso cref="InputChord"/>
    ///         <seealso cref="InputToken"/>
    ///     </para>
    /// </remarks>
    internal sealed class KeyCodeBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Keyboard keys contained within this binding.</summary>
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
        ///     🐣 Initializes a new instance of the <see cref="KeyCodeBinding"/> class
        ///     from a keyboard input chord.
        /// </summary>
        /// <param name="triggerType">🏷️ <i>Input action type used to evaluate the binding.</i></param>
        /// <param name="keys">⌨️ <i>Keyboard keys that form the input chord.</i></param>
        public KeyCodeBinding(
            InputActionType  triggerType,
            params KeyCode[] keys
            )
        {
            ArgumentNullException.ThrowIfNull(keys);

            if (keys.Length == 0)
                throw new ArgumentException(
                    "At least one keyboard key is required.",
                    nameof(keys)
                );

            Keys = keys;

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
            => string.Join("+", Keys);
    }
}
