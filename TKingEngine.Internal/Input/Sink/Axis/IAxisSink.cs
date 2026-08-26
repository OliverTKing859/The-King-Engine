using TKingEngine.API.Module.Input.Mapping.Axis;

namespace TKingEngine.Internal.Input.Sink.Axis
{
    /// <summary>
    ///     🤝 <b>Analog axis input sink contract</b> for receiving gamepad axis value changes.
    /// </summary>
    /// <remarks>
    ///     🕹️ Defines the callback used to forward normalized analog axis values
    ///     into an input state or other axis input consumer.
    /// </remarks>
    internal interface IAxisSink
    {
        /// <summary>🕹️ Handles a gamepad analog axis value change.</summary>
        /// <param name="axis">🕹️ <i>Gamepad axis whose value changed.</i></param>
        /// <param name="value">🚀 <i>Normalized axis value ranging from -1.0 to 1.0.</i></param>
        void OnGamepadAxis(GamepadAxis axis, double value);
    } 
}
