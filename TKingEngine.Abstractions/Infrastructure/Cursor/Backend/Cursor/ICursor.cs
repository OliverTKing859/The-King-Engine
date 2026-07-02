using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor.Modes;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor
{
    /// <summary>
    ///     Provides control over the system cursor state within the engine runtime.
    /// </summary>
    /// <remarks>
    ///     The cursor system abstracts platform-specific mouse cursor behavior
    ///     and exposes a unified API for changing visibility, lock state, and mode.
    /// </remarks>
    public interface ICursor
    {
        // ════════════════════════════════════════════════════════════
        // CURSOR CONTROL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Sets the current cursor mode (e.g. visible, hidden, locked).
        /// </summary>
        /// <param name="mode">
        ///     The desired cursor mode to apply.
        /// </param>
        void SetCursorMode(CursorMode mode);

        /// <summary>
        ///     Returns the currently active cursor mode.
        /// </summary>
        /// <returns>
        ///     The active <see cref="Modes"/> state.
        /// </returns>
        CursorMode GetCursorMode();
    }
}
