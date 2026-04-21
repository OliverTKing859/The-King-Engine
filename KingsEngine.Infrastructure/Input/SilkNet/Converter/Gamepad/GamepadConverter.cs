using Silk.NET.Input;

using TKingEngine.Abstractions.Input.Enums.Gamepad;

namespace TKingEngine.Infrastructure.Input.SilkNet.Converter.Gamepad
{
    /// <summary>
    /// Converts Silk.NET gamepad button names to engine GamepadButton enum.
    /// Maps Xbox-style controller buttons (A/B/X/Y, bumpers, triggers, d-pad, start/back).
    /// </summary>
    public static class GamepadConverter
    {
        /// <summary>
        /// Converts a Silk.NET ButtonName to an engine GamepadButton.
        /// Returns null if the button is not mapped.
        /// </summary>
        /// <param name="name">The Silk.NET button name to convert.</param>
        /// <returns>The corresponding GamepadButton, or null if no mapping exists.</returns>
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

            // ═══ Analog stick buttons (press down on sticks)
            ButtonName.LeftStick => GamepadButton.LeftStick,
            ButtonName.RightStick => GamepadButton.RightStick,

            // ═══ D-Pad directional buttons
            ButtonName.DPadUp => GamepadButton.DPadUp,
            ButtonName.DPadDown => GamepadButton.DPadDown,
            ButtonName.DPadLeft => GamepadButton.DPadLeft,
            ButtonName.DPadRight => GamepadButton.DPadRight,

            // ═══ Menu/system buttons
            ButtonName.Start => GamepadButton.Start,
            ButtonName.Back => GamepadButton.Back,
            ButtonName.Home => GamepadButton.Guide, // ═══ Xbox/PlayStation home button
            _ => null
        };
    }
}