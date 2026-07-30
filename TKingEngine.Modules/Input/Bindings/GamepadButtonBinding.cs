using TKingEngine.Modules.Input.Analyzer;

using TKingEngine.Abstractions.Module.Input.Composition;
using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

namespace TKingEngine.Modules.Input.Bindings
{
    /// <summary>
    ///     🎮 Represents a gamepad-button-based input binding consisting of
    ///     a primary button and optional modifier buttons.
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
    ///             <description><c>A Button</c></description>
    ///         </item>
    ///         <item>
    ///             <description><c>LT + RB</c></description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         This class is part of the high-level input binding layer
    ///         inside <see cref="TKingEngine.Modules.Input"/>.
    ///     </para>
    /// </remarks>
    public sealed class GamepadButtonBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ 📦 Cached main token for allocation-free evaluation
        private readonly InputToken mainToken;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Gets the primary gamepad button of this binding.</summary>
        public GamepadButton Button { get; }

        /// <summary>🎮 Gets the modifier buttons required for activation.</summary>
        public GamepadButton[] Modifiers { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a new gamepad button binding.
        /// </summary>
        /// <param name="button">
        ///     Primary gamepad button.
        /// </param>
        /// <param name="modifiers">
        ///     Optional modifier buttons required for activation.
        /// </param>
        public GamepadButtonBinding(
                   GamepadButton   button,
            params GamepadButton[] modifiers
            )
        {
            Button    = button;
            Modifiers = modifiers ?? Array.Empty<GamepadButton>();

            mainToken = new InputToken(
                InputDeviceType.Gamepad,
                (int)button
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
        ///     🎮 Checks whether all modifier buttons are currently held down.
        /// </summary>
        /// <param name="analyzer">
        ///     Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     <c>true</c> if all modifier buttons are active.
        /// </returns>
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
