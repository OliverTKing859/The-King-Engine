namespace TKingEngine.Abstractions.Module.Cursor.Modes
{
    /// <summary>
    ///     🖱️ Defines operational visibility and spatial confinement modes for the OS cursor.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Controls how the system cursor behaves within the application window boundary during frame execution.
    ///     </para>
    ///     <para>
    ///         Platform-specific implementations enforce these rules inside the infrastructure layer.
    ///     </para>
    /// </remarks>
    public enum CursorMode
    {
        /// <summary>🖱️ Cursor is fully visible and free to leave the window bounds.</summary>
        Visible,
        /// <summary>🖱️ Cursor is hidden from view but moves freely across bounds.</summary>
        Hidden,
        /// <summary>🖱️ Cursor is hidden and locked into the window center for camera look controls.</summary>
        Locked,

        /// <summary>🖱️ Cursor is visible but constrained within the window viewport bounds.</summary>
        Confined,
        /// <summary>🖱️ Cursor is hidden and constrained within the window viewport bounds.</summary>
        ConfinedHidden
    }
}
