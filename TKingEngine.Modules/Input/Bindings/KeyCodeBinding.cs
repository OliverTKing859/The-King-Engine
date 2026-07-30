using TKingEngine.Modules.Input.Analyzer;

using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

namespace TKingEngine.Modules.Input.Bindings
{
    /// <summary>
    ///     ⌨️ Represents a keyboard-based input binding consisting of
    ///     a primary key and optional modifier keys.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This binding is evaluated through <see cref="InputAnalyzer"/>
    ///         and acts as a high-level abstraction for gameplay actions.
    ///     </para>
    ///
    ///     <para>
    ///         Example bindings:
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description><c>W</c></description>
    ///         </item>
    ///     <item>
    ///     <description><c>CTRL + C</c></description>
    ///     </item>
    ///         <item>
    ///             <description><c>SHIFT + SPACE</c></description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         This class is part of the high-level input binding layer
    ///         inside <see cref="TKingEngine.Modules.Input"/>.
    ///     </para>
    /// </remarks>
    public sealed class KeyCodeBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ 📦 Cached main token for allocation-free evaluation
        private readonly InputToken mainToken;

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Gets the primary keyboard key of this binding.</summary>
        public KeyCode Key { get; }

        /// <summary>⌨️ Gets the modifier keys required for activation.</summary>
        /// <remarks>
        ///     All modifiers must be held down simultaneously
        ///     for the binding to become active.
        /// </remarks>
        public KeyCode[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⌨️ Creates a new keyboard binding.
        /// </summary>
        /// <param name="key">
        ///     Primary keyboard key.
        /// </param>
        /// <param name="modifiers">
        ///     Optional modifier keys required for activation.
        /// </param>
        public KeyCodeBinding(
                   KeyCode   key,
            params KeyCode[] modifiers
            )
        {
            Key       = key;
            Modifiers = modifiers ?? Array.Empty<KeyCode>();

            mainToken = new InputToken(
                InputDeviceType.Keyboard,
                (int)key
            );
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
        ///     ⌨️ Checks whether all modifier keys are currently held down.
        /// </summary>
        /// <param name="analyzer">
        ///     Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     <c>true</c> if all modifier keys are active.
        /// </returns>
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
