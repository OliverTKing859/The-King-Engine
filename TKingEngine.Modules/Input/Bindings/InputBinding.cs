using TKingEngine.Abstractions.Module.Input.Binding.Kind;

using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Bindings
{
    /// <summary>
    ///     🧠 Base abstraction for all input bindings inside the
    ///     <see cref="TKingEngine.Modules.Input"/> system.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputBinding"/> represents a high-level gameplay action
    ///         that can be evaluated independently of the underlying hardware device.
    ///     </para>
    ///     
    ///     <para>
    ///         Concrete implementations may represent:
    ///     </para>
    ///     
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Keyboard keys</description>
    ///         </item>
    ///         <item>
    ///             <description>Mouse buttons</description>
    ///         </item>
    ///         <item>
    ///             <description>Gamepad buttons</description>
    ///         </item>
    ///         <item>
    ///             <description>Analog gamepad axes</description>
    ///         </item>
    ///     </list>
    ///     
    ///     <para>
    ///         The binding system acts as the foundation for:
    ///     </para>
    ///     
    ///     <list type="bullet">
    ///         <item>
    ///             <description>Gameplay input abstraction</description>
    ///         </item>
    ///         <item>
    ///             <description>Rebinding systems</description>
    ///         </item>
    ///         <item>
    ///             <description>Input serialization</description>
    ///         </item>
    ///         <item>
    ///             <description>Device-independent action mapping</description>
    ///         </item>
    ///     </list>
    /// </remarks>
    public abstract class InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Gets the classification of this binding.
        /// </summary>
        /// <remarks>
        ///     Used to separate execution paths inside the input system
        ///     (e.g. Button vs Axis processing).
        ///     
        ///     This allows the engine to avoid unnecessary polymorphic evaluation
        ///     in hot-path input loops.
        /// </remarks>
        public abstract BindingKind Kind { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔼 Checks whether this binding is currently held down.
        /// </summary>
        /// <param name="analyzer">
        ///     🧠 Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     <c>true</c> if the binding is currently active.
        /// </returns>
        public abstract bool IsHeld(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Checks whether this binding was pressed during the current frame.
        /// </summary>
        /// <param name="analyzer">
        ///     🧠 Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     <c>true</c> if the binding transitioned from up to down.
        /// </returns>
        public abstract bool IsPressed(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Checks whether this binding was released during the current frame.
        /// </summary>
        /// <param name="analyzer">
        ///     🧠 Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     <c>true</c> if the binding transitioned from down to up.
        /// </returns>
        public abstract bool IsReleased(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⏱️ Gets the accumulated hold duration of this binding.
        /// </summary>
        /// <param name="analyzer">
        ///     Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     Hold duration in seconds.
        /// </returns>
        public abstract double GetHoldTime(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Checks whether this binding qualifies as a long press.
        /// </summary>
        /// <param name="analyzer">
        ///     Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     <c>true</c> if the hold duration exceeded the configured threshold.
        /// </returns>
        public abstract bool IsLongPressed(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Checks whether this binding was double-pressed.
        /// </summary>
        /// <param name="analyzer">
        ///     Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     <c>true</c> if two valid presses occurred inside the allowed time window.
        /// </returns>
        public abstract bool IsDoublePressed(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Gets the analog axis value of this binding.
        /// </summary>
        /// <param name="analyzer">
        ///     Active input analyzer used for evaluation.
        /// </param>
        /// <returns>
        ///     Analog value in the range [-1, 1].
        /// </returns>
        /// <remarks>
        ///     Digital bindings return <c>0f</c> by default.
        ///     Analog bindings such as gamepad sticks or triggers
        ///     should override this method.
        /// </remarks>
        public virtual float GetAxis(InputAnalyzer analyzer)
            => 0f;

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Serializes this binding into a persistent string representation.
        /// </summary>
        /// <returns>
        ///     Serialized binding data used for configuration files,
        ///     save systems, or input rebinding persistence.
        /// </returns>
        public abstract string Serialize();
    }
}