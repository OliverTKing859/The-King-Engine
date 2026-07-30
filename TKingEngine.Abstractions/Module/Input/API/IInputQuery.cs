using TKingEngine.Abstractions.Module.Input.Action.Handle;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🤝 High-level contract for querying frame-based input action states through input action handles.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides a high-level query abstraction intended for high-frequency runtime usage such as gameplay loops and update systems.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="InputActionHandle"/>
    ///     </para>
    /// </remarks>
    public interface IInputQuery
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // ACTION QUERIES – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Determines whether the action was initially triggered in the current frame step.
        /// </summary>
        /// <param name="handle">🧭 <i>The unique action handle to evaluate.</i></param>
        /// <returns><c>true</c> if the action was pressed this frame; otherwise, <c>false</c>.</returns>
        bool IsActionPressed(InputActionHandle handle);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Determines whether the action is currently held in an active state.
        /// </summary>
        /// <param name="handle">🧭 <i>The unique action handle to evaluate.</i></param>
        /// <returns><c>true</c> if the action is actively held down; otherwise, <c>false</c>.</returns>
        bool IsActionHeld(InputActionHandle handle);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Determines whether the action was released during the current frame step.
        /// </summary>
        /// <param name="handle">🧭 <i>The unique action handle to evaluate.</i></param>
        /// <returns><c>true</c> if the action was released this frame; otherwise, <c>false</c>.</returns>
        bool IsActionReleased(InputActionHandle handle);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Determines whether the action triggered a double-press event in the current frame step.
        /// </summary>
        /// <param name="handle">🧭 <i>The unique action handle to evaluate.</i></param>
        /// <returns><c>true</c> if double-pressed this frame; otherwise, <c>false</c>.</returns>
        bool IsActionDoublePressed(InputActionHandle handle);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Determines whether the action has reached the long-press threshold duration.
        /// </summary>
        /// <param name="handle">🧭 <i>The unique action handle to evaluate.</i></param>
        /// <returns><c>true</c> if held longer than the long-press threshold; otherwise, <c>false</c>.</returns>
        bool IsActionLongPressed(InputActionHandle handle);
    }
}
