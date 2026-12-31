using TKingEngine.API.Module.Cursor.Modes;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Cursor.Device
{
    /// <summary>
    ///     🤝 Abstraction contract for low-level hardware cursor manipulation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the low-level execution contract between high-level engine cursor state management 
    ///         and concrete windowing/input backends (e.g., Silk.NET, GLFW, SDL).
    ///     </para>
    ///     <para>
    ///         Implementations of this interface are strictly restricted to low-level hardware writes, 
    ///         including platform cursor mode updates and position teleports. All state logic and boundary checks 
    ///         remain entirely within the engine domain.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="CursorMode"/>
    ///         <seealso cref="Vec2F{T}"/>
    ///     </para>
    /// </remarks>
    public interface ICursorDevice
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CURSOR MODE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Applies the specified <see cref="CursorMode"/> to the underlying platform cursor.
        /// </summary>
        /// <param name="cursorMode">🗺️ <i>The target cursor mode to apply.</i></param>
        void SetMode(CursorMode cursorMode);

        // ════════════════════════════════════════════════════════════════════════════════
        // POSITION CONFINEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Teleports the hardware cursor to the specified screen position.
        /// </summary>
        /// <param name="position">🧮 <i>The targeted 2D screen coordinate in pixels.</i></param>
        void ConstrainPosition(Vec2F<double> position);
    }
}
