using TKingEngine.API.Module.Input.Action.Type;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Composition.Chord;

namespace TKingEngine.Modules.Input.Bindings
{
    /// <summary>
    ///     🏛️ Abstract base class defining the common <b>input binding</b> behavior
    ///     for digital and analog input bindings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputBinding"/> represents an input definition through an
    ///         <see cref="InputChord"/>. The chord provides the input tokens used to
    ///         evaluate the binding and exposes its configured <see cref="TriggerType"/>.
    ///     </para>
    ///
    ///     <para>
    ///         The base class defines the common evaluation contract for digital states,
    ///         trigger evaluation, analog input, binding classification, and serialization.
    ///         Concrete bindings provide the device-specific implementations of these operations.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Derived bindings include:</i>
    ///         <seealso cref="KeyCodeBinding"/>
    ///         <seealso cref="MouseButtonBinding"/>
    ///         <seealso cref="GamepadButtonBinding"/>
    ///         <seealso cref="AxisBinding"/>
    ///     </para>
    /// </remarks>
    internal abstract class InputBinding : IInputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     The chord contains the input tokens used to evaluate the binding.
        /// </remarks>
        public InputChord Chord { get; protected set; }

        /// <inheritdoc />
        public InputActionType TriggerType
            => Chord.TriggerType;

        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     The <see cref="BindingKind"/> identifies how the concrete binding is classified
        ///     within the input binding system.
        /// </remarks>
        public abstract BindingKind Kind { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // TRIGGER EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     The configured trigger type is evaluated through the binding's
        ///     <see cref="Chord"/>.
        /// </remarks>
        public bool IsTriggered(IInputAnalyzer analyzer)
        {
            ArgumentNullException.ThrowIfNull(analyzer);

            return analyzer.IsChordTriggered(Chord);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract bool IsHeld(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract bool IsPressed(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract bool IsReleased(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract bool IsLongPressed(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract bool IsDoublePressed(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     The default implementation returns <c>0.0</c>.
        ///     Concrete analog bindings can override this method to provide their input value.
        /// </remarks>
        public virtual double GetAxis(IInputAnalyzer analyzer)
            => 0.0;

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract string Serialize();
    }
}
