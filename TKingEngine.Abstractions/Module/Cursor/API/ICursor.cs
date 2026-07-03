using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices;
using TKingEngine.Abstractions.Module.Cursor.Modes;

namespace TKingEngine.Abstractions.Module.Cursor.API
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
        /// <summary>
        ///     Sets the current cursor mode (e.g. visible, hidden, locked).
        /// </summary>
        /// <param name="mode">
        ///     The desired cursor mode to apply.
        /// </param>
        void SetCursorMode(
            CursorMode cursorMode
        );

        /// <summary>
        ///     Returns the currently active cursor mode.
        /// </summary>
        /// <returns>
        ///     The active <see cref="Modes"/> state.
        /// </returns>
        CursorMode GetCursorMode();
    }
}
