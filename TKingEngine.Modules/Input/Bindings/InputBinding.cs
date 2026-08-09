using TKingEngine.Abstractions.Module.Input.Binding.Kind;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Gamepad;
using TKingEngine.Modules.Input.Bindings.Keyboard;
using TKingEngine.Modules.Input.Bindings.Mouse;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace TKingEngine.Modules.Input.Bindings
{
    /// <summary>
    ///     🏛️ <b>Abstract base class</b> representing a hardware-independent input binding within the input system.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputBinding"/> defines a high-level gameplay action abstraction that can be evaluated 
    ///         independently of specific hardware input devices.
    ///     </para>
    ///     <para>
    ///         The input binding infrastructure provides the foundation for:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>Device-agnostic gameplay action evaluation</description>
    ///             </item>
    ///             <item>
    ///                 <description>Runtime remapping and rebinding systems</description>
    ///             </item>
    ///             <item>
    ///                 <description>Input state persistence and serialization</description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="KeyCodeBinding"/>
    ///         <seealso cref="MouseButtonBinding"/>
    ///         <seealso cref="GamepadButtonBinding"/>
    ///         <seealso cref="InputAnalyzer"/>
    ///     </para>
    /// </remarks>
    public abstract class InputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Gets the functional classification kind of this input binding.
        /// </summary>
        /// <value>
        ///     The <see cref="BindingKind"/> that defines how this binding is processed by the input pipeline.
        /// </value>
        /// <remarks>
        ///     Categorizes execution paths inside the input system to avoid unnecessary polymorphic evaluation in high-performance hot loops.
        /// </remarks>
        public abstract BindingKind Kind { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔼 Evaluates whether this binding is currently maintained in a held state.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing raw device states.</i></param>
        /// <returns><c>true</c> if the binding conditions are active; otherwise, <c>false</c>.</returns>
        public abstract bool IsHeld(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Evaluates whether this binding was initially pressed during the current frame.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing raw device states.</i></param>
        /// <returns><c>true</c> if the binding state transitioned from inactive to active; otherwise, <c>false</c>.</returns>
        public abstract bool IsPressed(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Evaluates whether this binding was released during the current frame.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing raw device states.</i></param>
        /// <returns><c>true</c> if the binding state transitioned from active to inactive; otherwise, <c>false</c>.</returns>
        public abstract bool IsReleased(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⌛ Calculates the total continuous duration in seconds that this binding has been active.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing timing evaluation state.</i></param>
        /// <returns>The accumulated active hold time expressed in seconds.</returns>
        public abstract double GetHoldTime(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Evaluates whether this binding meets the long-press threshold criteria.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing timing evaluation state.</i></param>
        /// <returns><c>true</c> if the hold duration exceeds the long-press time window; otherwise, <c>false</c>.</returns>
        public abstract bool IsLongPressed(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Evaluates whether this binding experienced a double-press sequence within the configured window.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing timing evaluation state.</i></param>
        /// <returns><c>true</c> if two activation triggers occurred within the double-press timing interval; otherwise, <c>false</c>.</returns>
        public abstract bool IsDoublePressed(InputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Evaluates the normalized analog axis value for this binding.
        /// </summary>
        /// <param name="analyzer">🧠 <i>Active input analyzer instance providing analog hardware metrics.</i></param>
        /// <returns>A normalized float value between -1.0f and 1.0f representing axis deflection.</returns>
        /// <remarks>
        ///     Digital bindings return 0.0f by default.
        ///     Analog bindings such as <see cref = "GamepadAxisBinding" /> override this method to provide live axis values.
        /// </remarks>
        public virtual double GetAxis(InputAnalyzer analyzer)
            => 0f;

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Serializes the binding configuration into a compact string representation suitable for persistence or rebinding.
        /// </summary>
        /// <returns>A formatted string representing the serialized binding state suitable for storage or remapping.</returns>
        public abstract string Serialize();
    }
}