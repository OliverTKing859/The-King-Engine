using TKingEngine.Abstractions.Input.Enums.Gamepad;

namespace TKingEngine.Infrastructure.Input.SilkNet.Converter.Gamepad
{
    /// <summary>
    /// Provides mapping between physical gamepad axes and engine abstraction.
    /// </summary>
    /// <remarks>
    /// Unlike button converters, this class is a static identity mapping layer
    /// because Silk.NET and engine enums are already aligned.
    /// </remarks>
    public static class GamepadAxisConverter
    {
        // ═══ Left Stick
        public static GamepadAxis LeftStickX => GamepadAxis.LeftStickX;
        public static GamepadAxis LeftStickY => GamepadAxis.LeftStickY;

        // ═══ Right Stick
        public static GamepadAxis RightStickX => GamepadAxis.RightStickX;
        public static GamepadAxis RightStickY => GamepadAxis.RightStickY;
    }
}
