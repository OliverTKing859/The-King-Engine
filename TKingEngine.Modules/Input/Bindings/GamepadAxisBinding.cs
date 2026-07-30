using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Analyzer.Constants;

namespace TKingEngine.Modules.Input.Bindings
{
    /// <summary>
    ///     🎮 Represents an analog gamepad axis binding.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Axis bindings provide continuous analog input values
    ///         instead of discrete button states.
    ///     </para>
    ///
    ///     <para>
    ///         Typical examples include:
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Left analog stick</description>
    ///         </item>
    ///         <item>
    ///             <description>Right analog stick</description>
    ///         </item>
    ///         <item>
    ///             <description>Analog triggers</description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         Unlike button bindings, axis bindings primarily expose
    ///         analog values through <see cref="GetAxis(InputAnalyzer)"/>.
    ///     </para>
    /// </remarks>
    public sealed class GamepadAxisBinding : InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Gets the target gamepad axis.</summary>
        public GamepadAxis Axis { get; }

        /// <summary>⚙️ Gets the deadzone threshold used for analog filtering.</summary>
        public double Deadzone { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Creates a new gamepad axis binding.
        /// </summary>
        /// <param name="axis">
        ///     Target gamepad axis.
        /// </param>
        /// <param name="deadzone">
        ///     Deadzone threshold used for analog filtering.
        /// </param>
        public GamepadAxisBinding(
            GamepadAxis axis,
            double      deadzone = InputConstants.DefaultDeadzone
            )
        {
            Axis     = axis;
            Deadzone = deadzone;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Represents an analog input binding (Axis type).
        ///     This binding contributes to continuous input values
        ///     (e.g. movement sticks, triggers).
        ///
        ///     Unlike Button bindings, Axis bindings are evaluated as
        ///     floating-point contributions and are processed in a dedicated
        ///     axis evaluation pipeline to avoid mixed-type iteration overhead.
        /// </remarks>
        public override BindingKind Kind => BindingKind.Axis;

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Raw axis bindings do not expose digital hold states directly.
        /// </remarks>
        public override bool IsHeld(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Raw axis bindings do not expose digital press states directly.
        /// </remarks>
        public override bool IsPressed(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Raw axis bindings do not expose digital release states directly.
        /// </remarks>
        public override bool IsReleased(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override float GetAxis(InputAnalyzer analyzer)
            => analyzer.GetAxis(
                Axis,
                Deadzone
            );

        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING (not meaningful for raw axis)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Raw axis bindings do not track hold durations.
        /// </remarks>
        public override double GetHoldTime(InputAnalyzer analyzer)
            => 0;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Raw axis bindings do not support long-press detection.
        /// </remarks>
        public override bool IsLongPressed(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Raw axis bindings do not support double-press detection.
        /// </remarks>
        public override bool IsDoublePressed(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Serialize()
            => $"Axis:{(int)Axis}|Deadzone:{Deadzone}";
    }
}
