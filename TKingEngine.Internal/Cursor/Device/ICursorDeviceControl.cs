using TKingEngine.API.Module.Cursor.Modes;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Cursor.Device
{
    /// <summary>
    ///     🤝 Defines the control contract for applying cursor operations
    ///     to an active cursor device.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🛠️ The contract exposes the cursor operations required to control
    ///         the active device.
    ///     </para>
    ///
    ///     <para>
    ///         🖱️ Implementations provide operations for changing the cursor mode
    ///         and constraining the cursor to a specified position.
    ///     </para>
    ///
    ///     <para>
    ///         The contract does not define how the active cursor device is
    ///         acquired or managed.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="CursorMode"/>
    ///         <seealso cref="Vec2F{T}"/>
    ///     </para>
    /// </remarks>
    internal interface ICursorDeviceControl
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CURSOR MODE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Applies the specified cursor mode to the active cursor device.
        /// </summary>
        /// <param name="cursorMode">🗺️ <i>Cursor mode to apply.</i></param>
        void SetMode(CursorMode cursorMode);

        // ════════════════════════════════════════════════════════════════════════════════
        // POSITION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Constrains the active cursor to the specified position.
        /// </summary>
        /// <param name="position">🖱️ <i>Target cursor position in pixels.</i></param>
        void ConstrainPosition(Vec2F<double> position);
    }
}
