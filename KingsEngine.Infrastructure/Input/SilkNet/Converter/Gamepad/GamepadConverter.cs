using Silk.NET.Input;

using TKingEngine.Abstractions.Input.Enums.Gamepad;

namespace TKingEngine.Infrastructure.Input.SilkNet.Converter.Gamepad
{
    /// <summary>
    /// Converts Silk.NET gamepad button inputs into engine-specific gamepad representation.
    /// </summary>
    /// <remarks>
    /// Provides a unified abstraction layer for all supported controller layouts
    /// (Xbox, PlayStation, generic HID devices).
    /// </remarks>
    public static class GamepadConverter
    {
        /// <summary>
        /// Converts a Silk.NET gamepad button into an engine-defined button.
        /// </summary>
        /// <param name="name">The Silk.NET button name.</param>
        /// <returns>
        /// Matching <see cref="GamepadButton"/> or null if unsupported.
        /// </returns>
        public static GamepadButton? Convert(ButtonName name) => name switch
        {
            // ═══ Face buttons (Xbox layout)
            ButtonName.A => GamepadButton.A,
            ButtonName.B => GamepadButton.B,
            ButtonName.X => GamepadButton.X,
            ButtonName.Y => GamepadButton.Y,

            // ═══ Shoulder buttons
            ButtonName.LeftBumper => GamepadButton.LeftBumper,
            ButtonName.RightBumper => GamepadButton.RightBumper,

            // ═══ Stick buttons
            ButtonName.LeftStick => GamepadButton.LeftStick,
            ButtonName.RightStick => GamepadButton.RightStick,

            // ═══ D-Pad
            ButtonName.DPadUp => GamepadButton.DPadUp,
            ButtonName.DPadDown => GamepadButton.DPadDown,
            ButtonName.DPadLeft => GamepadButton.DPadLeft,
            ButtonName.DPadRight => GamepadButton.DPadRight,

            // ═══ System
            ButtonName.Start => GamepadButton.Start,
            ButtonName.Back => GamepadButton.Back,
            ButtonName.Home => GamepadButton.Guide,

            _ => null // ═══ Unsupported key
        };
    }
}
