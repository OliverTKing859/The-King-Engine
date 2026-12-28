using TKingEngine.API.Module.Input.Action.Type;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;
using TKingEngine.Modules.Input.Composition.Chord;

namespace TKingEngine.Modules.Input.Bindings
{
    /// <summary>
    ///     🤝 Defines the common <b>input binding contract</b> for evaluating digital and analog input.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="IInputBinding"/> represents an input definition through an
    ///         <see cref="InputChord"/> and exposes its classification, trigger type,
    ///         input evaluation, and serialization behavior.
    ///     </para>
    ///
    ///     <para>
    ///         Digital bindings provide state and trigger evaluation through
    ///         <see cref="IsHeld(IInputAnalyzer)"/>,
    ///         <see cref="IsPressed(IInputAnalyzer)"/>,
    ///         <see cref="IsReleased(IInputAnalyzer)"/>,
    ///         <see cref="IsLongPressed(IInputAnalyzer)"/>, and
    ///         <see cref="IsDoublePressed(IInputAnalyzer)"/>.
    ///         Analog bindings provide continuous values through
    ///         <see cref="GetAxis(IInputAnalyzer)"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Implemented by:</i>
    ///         <seealso cref="InputBinding"/>
    ///     </para>
    /// </remarks>
    internal interface IInputBinding
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎹 Input chord associated with this binding.</summary>
        InputChord      Chord       { get; }

        /// <summary>🏷️ Input action type used for trigger evaluation.</summary>
        InputActionType TriggerType { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // KIND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ Functional classification of this binding.</summary>
        BindingKind Kind { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // TRIGGER EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎯 Evaluates the binding according to its configured trigger type.</summary>
        /// <param name="analyzer">🧠 <i>Input analyzer used to evaluate the binding.</i></param>
        /// <returns><c>true</c> if the binding satisfies its trigger condition; otherwise, <c>false</c>.</returns>
        bool IsTriggered(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // DIGITAL INPUT CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 Evaluates whether the binding is currently held.</summary>
        /// <param name="analyzer">🧠 <i>Input analyzer used to evaluate the binding.</i></param>
        /// <returns><c>true</c> if the binding is held; otherwise, <c>false</c>.</returns>
        bool IsHeld(IInputAnalyzer analyzer);

        /// <summary>🚩 Evaluates whether the binding was pressed.</summary>
        /// <param name="analyzer">🧠 <i>Input analyzer used to evaluate the binding.</i></param>
        /// <returns><c>true</c> if the binding was pressed; otherwise, <c>false</c>.</returns>
        bool IsPressed(IInputAnalyzer analyzer);

        /// <summary>🔽 Evaluates whether the binding was released.</summary>
        /// <param name="analyzer">🧠 <i>Input analyzer used to evaluate the binding.</i></param>
        /// <returns><c>true</c> if the binding was released; otherwise, <c>false</c>.</returns>
        bool IsReleased(IInputAnalyzer analyzer);

        /// <summary>🚩 Evaluates whether the binding was long-pressed.</summary>
        /// <param name="analyzer">🧠 <i>Input analyzer used to evaluate the binding.</i></param>
        /// <returns><c>true</c> if the binding satisfies its long-press condition; otherwise, <c>false</c>.</returns>
        bool IsLongPressed(IInputAnalyzer analyzer);

        /// <summary>🚩 Evaluates whether the binding was double-pressed.</summary>
        /// <param name="analyzer">🧠 <i>Input analyzer used to evaluate the binding.</i></param>
        /// <returns><c>true</c> if the binding satisfies its double-press condition; otherwise, <c>false</c>.</returns>
        bool IsDoublePressed(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // ANALOG CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Gets the analog value represented by this binding.</summary>
        /// <param name="analyzer">🧠 <i>Input analyzer used to evaluate the analog input.</i></param>
        /// <returns>📦 <i>The current analog value of the binding.</i></returns>
        double GetAxis(IInputAnalyzer analyzer);

        // ════════════════════════════════════════════════════════════════════════════════
        // SERIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Serializes the binding configuration into a string representation.</summary>
        /// <returns>📄 <i>The serialized binding representation.</i></returns>
        string Serialize();
    }
}
