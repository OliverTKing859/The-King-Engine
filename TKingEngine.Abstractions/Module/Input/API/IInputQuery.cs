using TKingEngine.Abstractions.Module.Input.Action.Handle;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     ⚙️ Provides frame-based input action queries (handle-driven API).
    /// </summary>
    /// <remarks>
    ///     Query interface for runtime gameplay systems.
    ///     All calls are expected to be allocation-free and frame-safe.
    /// </remarks>
    public interface IInputQuery
    {
        // ════════════════════════════════════════════════════════════
        // ACTION QUERIES – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════
        /// <summary>Determines whether the specified action was pressed this frame.</summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionPressed(
            InputActionHandle handle
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>Determines whether the specified action is currently held down.</summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionHeld(
            InputActionHandle handle
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>Determines whether the specified action was released this frame.</summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionReleased(
            InputActionHandle handle
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>Determines whether the specified action was double-pressed this frame.</summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionDoublePressed(
            InputActionHandle handle
        );

        // ════════════════════════════════════════════════════════════
        /// <summary>Determines whether the specified action is currently long-pressed.</summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionLongPressed(
            InputActionHandle handle
        );
    }
}
