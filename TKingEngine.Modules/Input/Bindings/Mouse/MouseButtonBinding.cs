using TKingEngine.Modules.Input.Analyzer;

using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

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
        /// 📦  <i>Cached hardware device token for the primary input.</i>
        /// </summary>
        /// <remarks>
        ///     Only the primary input token is cached.
        ///     Modifier tokens are currently created during evaluation.
        /// </remarks
        private readonly InputToken mainToken;

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Gets the primary mouse button required for binding evaluation.</summary>
        public MouseButton Button { get; }

        /// <summary>🖱️ Gets the collection of modifier mouse buttons required for activation.</summary>
        public MouseButton[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="MouseButtonBinding"/> class with a specified primary mouse button and optional modifier buttons.
        /// </summary>
        /// <param name="button">🖱️ <i>The primary mouse button.</i></param>
        /// <param name="modifiers">🖱️ <i>Optional array of modifier mouse buttons that must be held concurrently.</i></param>
        public MouseButtonBinding(
            MouseButton button,
            params MouseButton[] modifiers
            )
        {
            Button    = button;
            Modifiers = modifiers ?? Array.Empty<MouseButton>();

            mainToken = new InputToken(InputDeviceType.Mouse,(int)button);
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

        /// <inheritdoc />
        public override bool IsPressed(InputAnalyzer analyzer)
            => analyzer.IsPressed(mainToken)
            && ModifiersDown(analyzer);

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
                return $"Mouse:{(int)Button}";

            var sb = new System.Text.StringBuilder();

            sb.Append("Mouse:");
            sb.Append((int)Button);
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
        ///     👋 Evaluates whether all registered modifier mouse button conditions are currently met.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing device state evaluation.</i></param>
        /// <returns><c>true</c> if all configured modifier buttons are active; otherwise, <c>false</c>.</returns>
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            for (int i = 0; i < Modifiers.Length; i++)
            {
                var m = Modifiers[i];

                if (!analyzer.IsDown(
                    new InputToken(InputDeviceType.Mouse, (int)m)))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
