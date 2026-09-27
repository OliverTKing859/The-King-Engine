using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Composition.Chord;
using TKingEngine.Modules.Input.Constant;

namespace TKingEngine.Modules.Input.Bindings.Axis
{
    /// <summary>
    ///     🧱 Concrete <b>gamepad axis binding</b> representing a continuous analog input.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="AxisBinding"/> associates a <see cref="GamepadAxis"/> with a
    ///         configurable <see cref="Deadzone"/> and evaluates its analog value through
    ///         an <see cref="IInputAnalyzer"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Unlike digital button bindings, an axis binding does not report digital
    ///         button states. Its input is exposed through <see cref="GetAxis(IInputAnalyzer)"/>
    ///         as a continuous analog value.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputBinding"/>
    ///         <seealso cref="IAxisBinding"/>
    ///         <seealso cref="GamepadAxis"/>
    ///         <seealso cref="IInputAnalyzer"/>
    ///     </para>
    /// </remarks>
    internal sealed class AxisBinding : InputBinding, IAxisBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 <i>Target gamepad analog axis represented by this binding.</i></summary>
        public GamepadAxis Axis { get; }

        /// <summary>⚙️ <i>Deadzone threshold applied when evaluating the analog input.</i></summary>
        public double Deadzone { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="AxisBinding"/> class
        ///     for the specified gamepad axis and deadzone threshold.
        /// </summary>
        /// <param name="triggerType">🏷️ <i>Input action type associated with the binding.</i></param>
        /// <param name="axis">🎮 <i>Target gamepad analog axis represented by the binding.</i></param>
        /// <param name="deadzone">⚙️ <i>Deadzone threshold applied when evaluating the analog input.</i></param>
        public AxisBinding(
            InputActionType triggerType,
            GamepadAxis     axis,
            double          deadzone = InputConstants.DefaultDeadzone
            )
        {
            if (!Enum.IsDefined(axis))
                throw new ArgumentOutOfRangeException(
                    nameof(axis),
                    axis,
                    "Invalid gamepad axis."
                );

            if (deadzone is < 0.0 or > 1.0)
                throw new ArgumentOutOfRangeException(
                    nameof(deadzone),
                    deadzone,
                    "Deadzone must be between 0.0 and 1.0."
                );

            Axis = axis;
            Deadzone = deadzone;

            Chord = new InputChord(triggerType);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override BindingKind Kind
            => BindingKind.Axis;

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings do not report digital button states.
        /// </remarks>
        public override bool IsHeld(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings do not report digital button states.
        /// </remarks>
        public override bool IsPressed(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings do not report digital button states.
        /// </remarks>
        public override bool IsReleased(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings do not report digital button states.
        /// </remarks>
        public override bool IsLongPressed(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings do not report digital button states.
        /// </remarks>
        public override bool IsDoublePressed(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override double GetAxis(IInputAnalyzer analyzer)
            => analyzer.GetAxis(Axis, Deadzone);

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Serialize()
            => $"Axis:{(int)Axis}|Deadzone:{Deadzone}";
    }
}
