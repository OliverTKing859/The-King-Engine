using TKingEngine.Abstractions.Module.Input.Binding.Kind;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;

using TKingEngine.Composition.Input.Chord;
using TKingEngine.Composition.Input.Constant;

using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Bindings.Gamepad
{
    /// <summary>
    ///     🧱 Concrete <b>gamepad axis binding implementation</b> providing continuous analog input metrics.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="GamepadAxisBinding"/> maps continuous physical controller inputs (such as analog thumbsticks or triggers) 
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
    public sealed class GamepadAxisBinding : InputBinding
    {        
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Cached input chord containing all keyboard tokens of this binding. 
        /// </summary>
        private readonly InputChord chord;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override InputChord Chord => chord;
        
        /// <summary>🎮 Gets the target gamepad analog axis.</summary>
        public GamepadAxis Axis { get; }

        /// <summary>⚙️ Gets the deadzone threshold used for analog filtering.</summary>
        public double Deadzone { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GamepadAxisBinding"/> class with a specified analog axis and deadzone threshold.
        /// </summary>
        /// <param name="axis">🎮 <i>The target gamepad analog axis.</i></param>
        /// <param name="deadzone">⚙️ <i>The deadzone threshold value used to filter mechanical drift.</i></param>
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
        public override BindingKind Kind
            => BindingKind.Axis;

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsHeld(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsPressed(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsReleased(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsLongPressed(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Axis bindings never report digital button states.
        /// </remarks>
        public override bool IsDoublePressed(InputAnalyzer analyzer)
            => false;

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override double GetAxis(InputAnalyzer analyzer)
            => analyzer.GetAxis(Axis, Deadzone);

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Serialize()
            => $"Axis:{(int)Axis}|Deadzone:{Deadzone}";
    }
}
