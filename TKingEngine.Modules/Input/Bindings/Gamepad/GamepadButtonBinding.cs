using TKingEngine.Modules.Input.Analyzer;

using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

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
        /// <summary>🎮 Gets the primary gamepad button required for binding evaluation.</summary>
        public GamepadButton Button { get; }

        /// <summary>🎮 Gets the collection of modifier gamepad buttons required for activation.</summary>
        public GamepadButton[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadButtonBinding"/> class with a specified primary gamepad button and optional modifier buttons.
        /// </summary>
        /// <param name="button">🎮 <i>The primary gamepad button.</i></param>
        /// <param name="modifiers">🎮 <i>Optional array of modifier buttons that must be held concurrently.</i></param>
        public GamepadButtonBinding(
                   GamepadButton   button,
            params GamepadButton[] modifiers
            )
        {
            Button    = button;
            Modifiers = modifiers ?? Array.Empty<GamepadButton>();

            mainToken = new InputToken(InputDeviceType.Gamepad,(int)button);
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

        // ════════════════════════════════════════════════════════════════════════════════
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
                return $"Gamepad:{(int)Button}";

            var sb = new System.Text.StringBuilder();

            sb.Append("Gamepad:");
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
        ///     👋 Evaluates whether all registered modifier gamepad button conditions are currently met.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing device state evaluation.</i></param>
        /// <returns><c>true</c> if all configured modifier buttons are held; otherwise, <c>false</c>.</returns>
        private bool ModifiersDown(InputAnalyzer analyzer)
        {
            for (int i = 0; i < Modifiers.Length; i++)
            {
                var m = Modifiers[i];

                if (!analyzer.IsDown(new InputToken(InputDeviceType.Gamepad, (int)m)))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
