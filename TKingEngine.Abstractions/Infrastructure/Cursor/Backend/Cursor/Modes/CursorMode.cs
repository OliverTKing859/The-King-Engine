namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor.Modes
{
    /// <summary>
    /// Defines cursor visibility and confinement behavior.
    /// </summary>
    /// <remarks>
    /// Used to control how the OS cursor behaves within the game window.
    ///
    /// Typical usage:
    /// - <see cref="Locked"/> for FPS camera control
    /// - <see cref="Visible"/> for UI interaction
    ///
    /// Platform-specific implementations are handled in the Infrastructure Layer.
    /// </remarks>
    public enum CursorMode
    {
        /// <summary>Cursor is visible and unrestricted.</summary>
        Visible,

        /// <summary>Cursor is hidden but not locked.</summary>
        Hidden,

        /// <summary>Cursor is hidden and locked to the window center.</summary>
        Locked,

        /// <summary>Cursor is confined within the window bounds.</summary>
        Confined,

        /// <summary>Cursor is confined and hidden.</summary>
        ConfinedHidden
    }
}
