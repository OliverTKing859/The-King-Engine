using TKingEngine.Abstractions.Module.Input.Action.Type;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Chord;

namespace TKingEngine.Modules.Input.Bindings
{
    /// <summary>
    ///     🏛️ Abstract base class representing a hardware-independent input binding
    ///     within the input system.
    /// </summary>
    /// <remarks>
    ///     An <see cref="InputBinding"/> defines a high-level gameplay input
    ///     abstraction that can be evaluated independently of specific hardware
    ///     input devices.
    ///
    ///     Each binding is represented by an <see cref="InputChord"/>, allowing
    ///     multiple input tokens to participate in a single binding condition.
    ///
    ///     This permits combinations such as:
    ///     <list type="bullet">
    ///         <item>CTRL + SHIFT + A</item>
    ///         <item>CTRL + Gamepad.A</item>
    ///         <item>Mouse.Left + Keyboard.Shift</item>
    ///         <item>Gamepad.LeftShoulder + Gamepad.A</item>
    ///     </list>
    ///
    ///     The binding infrastructure provides the foundation for:
    ///     <list type="bullet">
    ///         <item>Device-agnostic gameplay action evaluation</item>
    ///         <item>Runtime remapping and rebinding systems</item>
    ///         <item>Input state persistence and serialization</item>
    ///         <item>Multi-token chord evaluation</item>
    ///     </list>
    /// </remarks>
    internal abstract class InputBinding : IInputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎹 Gets the input chord associated with this binding.</summary>
        /// <remarks>
        ///     The chord contains all input tokens required to evaluate the binding.
        ///     No distinction is made between primary and modifier inputs.
        /// </remarks>
        public InputChord Chord { get; protected set; }

        /// <summary>🏷️ Gets the trigger evaluation type of the primary chord token.</summary>
        public InputActionType TriggerType
            => Chord.TriggerType;

        // ════════════════════════════════════════════════════════════════════════════════
        // TRIGGER EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎯 Evaluates the binding according to the trigger type defined
        ///     by the primary token of its input chord.
        /// </summary>
        /// <remarks>
        ///     Modifier tokens are always evaluated as held inputs.
        ///     The configured trigger type applies only to the primary token.
        /// </remarks>
        /// <param name="analyzer">
        ///     🧠 <i>Active input analyzer instance providing raw device states.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if the complete binding satisfies its
        ///     configured trigger condition; otherwise, <see langword="false"/>.
        /// </returns>
        public bool IsTriggered(IInputAnalyzer analyzer)
            => analyzer.IsChordTriggered(Chord);

        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Gets the functional classification kind of this input binding.
        /// </summary>
        /// <remarks>
        ///     The <see cref="BindingKind"/> defines how this binding is processed
        ///     by the input pipeline.
        ///
        ///     Categorizing execution paths allows the input system to avoid
        ///     unnecessary polymorphic evaluation inside high-performance hot loops.
        /// </remarks>
        public abstract BindingKind Kind { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔼 Evaluates whether this binding is currently maintained in a held state.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing raw device states.</i></param>
        /// <returns><c>true</c> if all chord tokens are currently held; otherwise, <c>false</c>.</returns>
        public abstract bool IsHeld(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Evaluates whether this binding was triggered during the current frame.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing raw device states.</i></param>
        /// <returns><c>true</c> if the input chord was triggered; otherwise, <c>false</c>.</returns>
        public abstract bool IsPressed(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Evaluates whether this binding was released during the current frame.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing raw device states.</i></param>
        /// <returns><c>true</c> if the binding transitioned from an active state to an inactive state; otherwise, <c>false</c>.</returns>
        public abstract bool IsReleased(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Evaluates whether this binding meets the long-press threshold criteria.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing timing evaluation state.</i></param>
        /// <returns><c>true</c> if the hold duration exceeds the long-press time window; otherwise, <c>false</c>.</returns>
        public abstract bool IsLongPressed(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Evaluates whether this binding experienced a double-press sequence
        ///     within the configured timing window.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing timing evaluation state.</i></param>
        /// <returns><c>true</c> if two activation triggers occurred within the double-press timing interval; otherwise, <c>false</c>.</returns>
        public abstract bool IsDoublePressed(IInputAnalyzer analyzer);
        
        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Evaluates the normalized analog axis value for this binding.
        /// </summary>
        /// <remarks>
        ///     Digital bindings return 0.0 by default.
        ///     Analog bindings such as <see cref="GamepadAxisBinding"/> override this
        ///     method to provide live axis values.
        /// </remarks>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing analog hardware metrics.</i></param>
        /// <returns>A normalized value between -1.0 and 1.0 representing axis deflection.</returns>
        public virtual double GetAxis(IInputAnalyzer analyzer)
            => 0.0;

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Serializes the binding configuration into a compact string representation
        ///     suitable for persistence or rebinding.
        /// </summary>
        /// <returns>A formatted string representing the serialized binding state.</returns>
        public abstract string Serialize();
    }
}
