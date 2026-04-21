using SilkMouseButton = Silk.NET.Input.MouseButton;
using EngineMouseButton = TKingEngine.Abstractions.Input.Enums.Mouse.MouseButton;

namespace TKingEngine.Infrastructure.Input.SilkNet.Converter.Mouse
{
    /// <summary>
    /// Converts Silk.NET mouse buttons to engine MouseButton enum.
    /// Supports standard buttons (left, right, middle) and additional side buttons.
    /// </summary>
    public static class MouseConverter
    {
        /// <summary>
        /// Converts a Silk.NET MouseButton to an engine MouseButton.
        /// Returns null if the button is not mapped.
        /// </summary>
        /// <param name="button">The Silk.NET mouse button to convert.</param>
        /// <returns>The corresponding MouseButton, or null if no mapping exists.</returns>
        public static EngineMouseButton? Convert(SilkMouseButton button) => button switch
        {
            SilkMouseButton.Left => EngineMouseButton.Left,
            SilkMouseButton.Right => EngineMouseButton.Right,
            SilkMouseButton.Middle => EngineMouseButton.Middle,
            SilkMouseButton.Button4 => EngineMouseButton.Button4, // ═══ Side button (back)
            SilkMouseButton.Button5 => EngineMouseButton.Button5, // ═══ Side button (forward)
            _ => null
        };
    }
}