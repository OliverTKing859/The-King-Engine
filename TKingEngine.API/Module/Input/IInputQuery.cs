using TKingEngine.API.Module.Input.Action.Handle;

namespace TKingEngine.API.Module.Input
{
    /// <summary>
    ///     🤝 Defines handle-based queries for the runtime state of input actions.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🔍 Provides action state queries using <see cref="InputActionHandle"/>
    ///         identifiers rather than exposing the underlying action instances.
    ///     </para>
    /// </remarks>
    public interface IInputQuery
    {
        /// <summary>
        ///     🔍 Determines whether the specified action was pressed during the current frame.
        /// </summary>
        /// <param name="handle">🔍 <i>Handle identifying the action to query.</i></param>
        /// <returns>🟢 <i><see langword="true"/> when the action was just pressed; otherwise, <see langword="false"/>.</i></returns>
        bool IsActionPressed(InputActionHandle handle);

        /// <summary>
        ///     🔍 Determines whether the specified action is currently held.
        /// </summary>
        /// <param name="handle">🔍 <i>Handle identifying the action to query.</i></param>
        /// <returns>🟢 <i><see langword="true"/> when the action is held; otherwise, <see langword="false"/>.</i></returns>
        bool IsActionHeld(InputActionHandle handle);

        /// <summary>
        ///     🔍 Determines whether the specified action was released during the current frame.
        /// </summary>
        /// <param name="handle">🔍 <i>Handle identifying the action to query.</i></param>
        /// <returns>🟢 <i><see langword="true"/> when the action was just released; otherwise, <see langword="false"/>.</i></returns>
        bool IsActionReleased(InputActionHandle handle);

        /// <summary>
        ///     🔍 Determines whether the specified action was double-pressed.
        /// </summary>
        /// <param name="handle">🔍 <i>Handle identifying the action to query.</i></param>
        /// <returns>🟢 <i><see langword="true"/> when a double press was detected; otherwise, <see langword="false"/>.</i></returns>
        bool IsActionDoublePressed(InputActionHandle handle);

        /// <summary>
        ///     🔍 Determines whether the specified action was long-pressed.
        /// </summary>
        /// <param name="handle">🔍 <i>Handle identifying the action to query.</i></param>
        /// <returns>🟢 <i><see langword="true"/> when a long press was detected; otherwise, <see langword="false"/>.</i></returns>
        bool IsActionLongPressed(InputActionHandle handle);

        /// <summary>
        ///     🕹️ Gets the accumulated analog axis value of the specified action.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         📦 Returns the combined value of the action's analog bindings in the
        ///         range <c>[-1.0, 1.0]</c>. Actions without analog bindings return <c>0.0</c>.
        ///     </para>
        /// </remarks>
        /// <param name="handle">🔍 <i>Handle identifying the action to query.</i></param>
        /// <returns>📦 <i>The current analog value of the action.</i></returns>
        double GetActionValue(InputActionHandle handle);
    }
}
