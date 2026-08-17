using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Constant;

namespace TKingEngine.Modules.Input.Bindings.Axis
{
    /// <summary>
    ///     🧱 Concrete <b>gamepad axis binding implementation</b> providing continuous analog input metrics.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="AxisBinding"/> maps continuous physical controller inputs (such as analog thumbsticks or triggers) 
    ///         to normalized float values using an <see cref="InputAnalyzer"/>.
    ///     </para>
    ///     <para>
    ///         Unlike digital button bindings, axis bindings evaluate signal intensity and apply threshold filtering 
    ///         via a configured deadzone parameter.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputBinding"/>
    ///         <seealso cref="GamepadAxis"/>
    ///         <seealso cref="InputAnalyzer"/>
    ///     </para>
    /// </remarks>
    internal sealed class AxisBinding : InputBinding, IAxisBinding
    {       
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>🎮 Gets the target gamepad analog axis.</summary>
        public GamepadAxis Axis { get; }

        /// <summary>⚙️ Gets the deadzone threshold used for analog filtering.</summary>
        public double Deadzone { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="AxisBinding"/> class with a specified analog axis and deadzone threshold.
        /// </summary>
        /// <param name="axis">🎮 <i>The target gamepad analog axis.</i></param>
        /// <param name="deadzone">⚙️ <i>The deadzone threshold value used to filter mechanical drift.</i></param>
        public AxisBinding(
            InputActionType triggerType,
            GamepadAxis     axis,
            double          deadzone = InputConstants.DefaultDeadzone
            )
        {
            Axis     = axis;
            Deadzone = deadzone;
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
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsHeld(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsPressed(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsReleased(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsLongPressed(IInputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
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
