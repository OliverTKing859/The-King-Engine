using TKingEngine.API.Module.Input.Mapping.Axis;

namespace TKingEngine.Internal.Input.Sink.Axis
{
    internal interface IAxisSink
    {
        /// <summary>🕹️ Handles analog gamepad axis value changes.</summary>
        /// <param name="axis">🕹️ <i>The gamepad axis that registered movement.</i></param>
        /// <param name="value">🚀 <i>The normalized axis value ranging from -1.0 to 1.0.</i></param>
        void OnGamepadAxis(
            GamepadAxis axis,
            double      value
        );
    }
}
