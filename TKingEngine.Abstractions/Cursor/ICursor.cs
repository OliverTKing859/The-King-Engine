using TKingEngine.Abstractions.Cursor.Enum;

namespace TKingEngine.Abstractions.Cursor
{
    public interface ICursor
    {
        // ════════════════════════════════════════════════════════════
        // CURSOR CONTROL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Updates the current state of the mouse cursor.
        /// </summary>
        /// <param name="mode">The desired <see cref="CursorMode"/>.</param>
        void SetCursorMode(CursorMode mode);

        /// <summary>
        /// Gets the current active <see cref="CursorMode"/>.
        /// </summary>
        /// <returns>The current <see cref="CursorMode"/> of the primary input device.</returns>
        CursorMode GetCursorMode();
    }
}
