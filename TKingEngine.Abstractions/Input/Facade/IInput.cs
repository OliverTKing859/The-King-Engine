using TKingEngine.Abstractions.Input.Enums.Cursor;

namespace TKingEngine.Abstractions.Input.Facade
{
    /// <summary>
    /// Provides a high-level input action system.
    /// </summary>
    /// <remarks>
    /// <see cref="IInput"/> abstracts raw input into named actions,
    /// allowing gameplay systems to remain decoupled from physical input devices.
    ///
    /// Example:
    /// "Jump" → Spacebar / Gamepad A
    ///
    /// This interface is typically implemented in the Core Layer and consumes
    /// data from <see cref="Sink.IInputSink"/>.
    ///
    /// Part of the Abstraction Layer (<see cref="TKingEngine.Abstractions"/>).
    /// </remarks>
    public interface IInput
    {
        // ════════════════════════════════════════════════════════════
        // ACTION QUERIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Determines whether the specified action was pressed this frame.
        /// </summary>
        /// <param name="name">The action name.</param>
        /// <returns><c>true</c> if the action was pressed; otherwise <c>false</c>.</returns>
        bool IsActionPressed(string mapName, string actionName);

        /// <summary>
        /// Determines whether the specified action is currently held down.
        /// </summary>
        /// <param name="name">The action name.</param>
        /// <returns><c>true</c> if the action is held; otherwise <c>false</c>.</returns>
        bool IsActionHeld(string mapName, string actionName);

        /// <summary>
        /// Determines whether the specified action was released this frame.
        /// </summary>
        /// <param name="name">The action name.</param>
        /// <returns><c>true</c> if the action was released; otherwise <c>false</c>.</returns>
        bool IsActionReleased(string mapName, string actionName);

        bool IsActionDoublePressed(string mapName, string actionName);

        bool IsActionLongPressed(string mapName, string actionName);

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
