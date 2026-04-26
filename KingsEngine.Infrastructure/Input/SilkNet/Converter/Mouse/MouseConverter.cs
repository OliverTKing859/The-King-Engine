using SilkMouseButton = Silk.NET.Input.MouseButton;
using EngineMouseButton = TKingEngine.Abstractions.Input.Enums.Mouse.MouseButton;

namespace TKingEngine.Infrastructure.Input.SilkNet.Converter.Mouse
{
    /// <summary>
    /// Converts Silk.NET mouse buttons into the internal engine representation.
    /// </summary>
    /// <remarks>
    /// This class acts as a pure mapping layer between <see cref="Silk.NET.Input.MouseButton"/>
    /// and <see cref="TKingEngine.Abstractions.Input.Enums.Mouse.MouseButton"/>.
    /// 
    /// No runtime state is stored. This class is fully deterministic and thread-safe.
    /// </remarks>
    public static class MouseConverter
    {
        /// <summary>
        /// Converts a Silk.NET mouse button into the engine-specific mouse button enum.
        /// </summary>
        /// <param name="button">The Silk.NET mouse button input.</param>
        /// <returns>
        /// Corresponding <see cref="EngineMouseButton"/> if mapping exists, otherwise null.
        /// </returns>
        public static EngineMouseButton? Convert(SilkMouseButton button) => button switch
        {
            SilkMouseButton.Left => EngineMouseButton.Left,
            SilkMouseButton.Right => EngineMouseButton.Right,
            SilkMouseButton.Middle => EngineMouseButton.Middle,
            SilkMouseButton.Button4 => EngineMouseButton.Button4, // ═══ Side button (back navigation)
            SilkMouseButton.Button5 => EngineMouseButton.Button5, // ═══ Side button (forward navigation)

            _ => null // ═══ Unsupported mouse input
        };
    }
}
