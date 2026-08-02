using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices;
using TKingEngine.Abstractions.Module.Cursor.Modes;

namespace TKingEngine.Abstractions.Module.Cursor.API
{
    /// <summary>
    ///     🤝 High-level API contract for controlling cursor operation modes across engine modules.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>ICursor</b> interface exposes a unified public contract for controlling cursor settings without exposing backend infrastructure.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="CursorMode"/>
    ///     </para>
    /// </remarks>
    public interface ICursor
    {
        /// <summary>
        ///     ⚙️ Requests a cursor mode change.
        /// </summary>
        /// <param name="cursorMode">🖱️ <i>The target cursor mode to set.</i></param>
        void SetCursorMode(
            CursorMode cursorMode
        );

        /// <summary>
        ///     🖱️ Retrieves the currently active cursor operational mode.
        /// </summary>
        /// <returns>The active <see cref="CursorMode"/> state.</returns>
        CursorMode GetCursorMode();
    }
}
