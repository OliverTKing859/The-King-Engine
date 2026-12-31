using TKingEngine.API.Module.Input.Mapping.Axis;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings.Kind;

namespace TKingEngine.Modules.Input.Bindings.Axis
{
    /// <summary>
    ///     🤝 Defines the contract for <b>analog axis bindings</b> that provide continuous input values.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="IAxisBinding"/> identifies a gamepad axis, its configured deadzone,
    ///         and the binding kind used to classify the input.
    ///     </para>
    ///
    ///     <para>
    ///         Unlike digital bindings, axis bindings expose their input through
    ///         <see cref="GetAxis(IInputAnalyzer)"/> and provide a continuous analog value.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Implemented by:</i>
    ///         <seealso cref="AxisBinding"/>
    ///     </para>
    /// </remarks>
    internal interface IAxisBinding
    {
        /// <summary>🎮 <i>Target gamepad analog axis represented by this binding.</i></summary>
        GamepadAxis Axis { get; }

        /// <summary>⚙️ <i>Binding kind identifying this binding as an analog axis.</i></summary>
        BindingKind Kind { get; }

        /// <summary>⚙️ <i>Deadzone threshold applied when evaluating the analog input.</i></summary>
        double Deadzone  { get; }

        /// <summary>🎮 <i>Gets the current analog value of the configured axis.</i></summary>
        /// <param name="analyzer">🧠 <i>Input analyzer used to evaluate the axis state.</i></param>
        /// <returns>📦 <i>The current analog axis value.</i></returns>
        double GetAxis(IInputAnalyzer analyzer);

        /// <summary>📜 <i>Serializes the axis binding into its textual representation.</i></summary>
        /// <returns>📄 <i>The serialized representation of the binding.</i></returns>
        string Serialize();
    }
}
