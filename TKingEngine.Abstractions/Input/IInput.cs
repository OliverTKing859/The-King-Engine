using TKingEngine.Abstractions.Input.Enums.Cursor;
using TKingEngine.Abstractions.Input.Handle;

namespace TKingEngine.Abstractions.Input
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
    /// Supports two query styles:
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// <b>Handle-based</b> (preferred) – compile-time safe, allocation-free, autocomplete-friendly.
    /// Use <see cref="InputActionHandle"/> defined in a static handle class per map.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// <b>String-based</b> – flexible but runtime-only. Useful for tooling, editors, or dynamic bindings.
    /// </description>
    /// </item>
    /// </list>
    ///
    /// Part of the Abstraction Layer (<see cref="TKingEngine.Abstractions"/>).
    /// </remarks>
    public interface IInput
    {
        // ════════════════════════════════════════════════════════════
        // CONTEXT SWITCHING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Enables the specified context, activating all its associated maps.
        /// The system is additive – other active contexts are not affected.
        /// </summary>
        /// <param name="handle">The context to enable.</param>
        void EnableContext(InputContextHandle handle);

        /// <summary>
        /// Disables the specified context, deactivating all its associated maps.
        /// </summary>
        /// <param name="handle">The context to disable.</param>
        void DisableContext(InputContextHandle handle);


        // ════════════════════════════════════════════════════════════
        // ACTION QUERIES – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Determines whether the specified action was pressed this frame.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionPressed(InputActionHandle handle);

        /// <summary>
        /// Determines whether the specified action is currently held down.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionHeld(InputActionHandle handle);

        /// <summary>
        /// Determines whether the specified action was released this frame.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionReleased(InputActionHandle handle);

        /// <summary>
        /// Determines whether the specified action was double-pressed this frame.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionDoublePressed(InputActionHandle handle);

        /// <summary>
        /// Determines whether the specified action is currently long-pressed.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionLongPressed(InputActionHandle handle);

        // ════════════════════════════════════════════════════════════
        // ACTION QUERIES – STRING BASED (fallback / tooling)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Determines whether the specified action was pressed this frame.
        /// </summary>
        /// <param name="mapName">The action map name.</param>
        /// <param name="actionName">The action name.</param>
        bool IsActionPressed(string mapName, string actionName);

        /// <summary>
        /// Determines whether the specified action is currently held down.
        /// </summary>
        /// <param name="mapName">The action map name.</param>
        /// <param name="actionName">The action name.</param>
        bool IsActionHeld(string mapName, string actionName);

        /// <summary>
        /// Determines whether the specified action was released this frame.
        /// </summary>
        /// <param name="mapName">The action map name.</param>
        /// <param name="actionName">The action name.</param>
        bool IsActionReleased(string mapName, string actionName);

        /// <summary>
        /// Determines whether the specified action was double-pressed this frame.
        /// </summary>
        /// <param name="mapName">The action map name.</param>
        /// <param name="actionName">The action name.</param>
        bool IsActionDoublePressed(string mapName, string actionName);

        /// <summary>
        /// Determines whether the specified action is currently long-pressed.
        /// </summary>
        /// <param name="mapName">The action map name.</param>
        /// <param name="actionName">The action name.</param>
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
