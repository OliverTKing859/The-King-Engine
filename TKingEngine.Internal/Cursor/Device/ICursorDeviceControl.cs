using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Cursor.Device
{
    internal interface ICursorDeviceControl
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CURSOR MODE
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     🖱️ Applies the specified cursor mode to the active hardware device.
        /// </summary>
        /// <param name="cursorMode">
        ///     🗺️ <i>The target cursor mode.</i>
        /// </param>
        void SetMode(CursorMode cursorMode);

        // ════════════════════════════════════════════════════════════════════════════════
        // POSITION
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     🖱️ Moves the active hardware cursor to the specified position.
        /// </summary>
        /// <param name="position">
        ///     🧮 <i>The target screen position in pixels.</i>
        /// </param>
        void ConstrainPosition(Vec2F<double> position);
    }
}
