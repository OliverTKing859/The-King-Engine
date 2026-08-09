using TKingEngine.Modules.Input.Analyzer;

using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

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
        /// 📦  <i>Cached hardware device token for the primary input.</i>
        /// </summary>
        /// <remarks>
        ///     Only the primary input token is cached.
        ///     Modifier tokens are currently created during evaluation.
        /// </remarks
        private readonly InputToken mainToken;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Gets the primary keyboard key code required for binding evaluation.</summary>
        public KeyCode Key { get; }

        /// <summary>⌨️ Gets the collection of modifier keyboard key codes required for activation.</summary>
        public KeyCode[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="KeyCodeBinding"/> class with a specified primary key and optional modifier keys.
        /// </summary>
        /// <param name="key">⌨️ <i>The primary keyboard key code.</i></param>
        /// <param name="modifiers">⌨️ <i>Optional array of modifier key codes that must be held concurrently.</i></param>
        public KeyCodeBinding(
                   KeyCode   key,
            params KeyCode[] modifiers
            )
        {
            Key       = key;
            Modifiers = modifiers ?? Array.Empty<KeyCode>();

            mainToken = new InputToken(InputDeviceType.Keyboard,(int)key);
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
            => analyzer.IsDown(mainToken)
            && ModifiersDown(analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsPressed(InputAnalyzer analyzer)
            => analyzer.IsPressed(mainToken)
            && ModifiersDown(analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsReleased(InputAnalyzer analyzer)
            => analyzer.IsReleased(mainToken)
            && ModifiersDown(analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override double GetHoldTime(InputAnalyzer analyzer)
            => analyzer.GetHoldTime(mainToken);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override bool IsLongPressed(InputAnalyzer analyzer)
            => analyzer.IsLongPressed(mainToken);

        /// <inheritdoc />
        public override bool IsDoublePressed(InputAnalyzer analyzer)
            => analyzer.IsDoublePressed(mainToken);

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Serialize()
        {
            if (Modifiers.Length == 0)
                return $"Key:{(int)Key}";

            var sb = new System.Text.StringBuilder();

            sb.Append("Key:");
            sb.Append((int)Key);
            sb.Append("|Mods:");

            for (int i = 0; i < Modifiers.Length; i++)
            {
                sb.Append((int)Modifiers[i]);

                if (i < Modifiers.Length - 1)
                    sb.Append(',');
            }

            return sb.ToString();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Evaluates whether all registered modifier key conditions are currently met.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing device state evaluation.</i></param>
        /// <returns><c>true</c> if all configured modifier keys are pressed; otherwise, <c>false</c>.</returns>
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            for (int i = 0; i < Modifiers.Length; i++)
            {
                var m = Modifiers[i];

                if (!analyzer.IsDown(
                    new InputToken(InputDeviceType.Keyboard, (int)m)))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
