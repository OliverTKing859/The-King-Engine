using TKingEngine.Abstractions.Engine.Module.Input.Action.Handle;

namespace TKingEngine.Abstractions.Engine.Module.Input
{
    /// <summary>
    ///     Provides a high-level input action system.
    /// </summary>
    /// <remarks>
    ///     <see cref="IInput"/> abstracts raw input into named actions,
    ///     allowing gameplay systems to remain decoupled from physical input devices.
    ///
    ///     Example:
    ///     "Jump" → Spacebar / Gamepad A
    ///
    ///     This interface is typically implemented in the Core Layer and consumes
    ///     data from <see cref="Sink.IInputSink"/>.
    ///
    ///     Supports two query styles:
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///                 <b>Handle-based</b> (preferred) – compile-time safe, allocation-free, autocomplete-friendly.
    ///                 Use <see cref="InputActionHandle"/> defined in a static handle class per map.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///             <b>String-based</b> – flexible but runtime-only. Useful for tooling, editors, or dynamic bindings.
    ///             </description>
    ///         </item>
    ///     </list>
    ///
    ///     Part of the Abstraction Layer (<see cref="Abstractions"/>).
    /// </remarks>
    public interface IInput
    {
        // ════════════════════════════════════════════════════════════
        // ACTION QUERIES – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Determines whether the specified action was pressed this frame.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionPressed(InputActionHandle handle);

        /// <summary>
        ///     Determines whether the specified action is currently held down.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionHeld(InputActionHandle handle);

        /// <summary>
        ///     Determines whether the specified action was released this frame.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionReleased(InputActionHandle handle);

        /// <summary>
        ///     Determines whether the specified action was double-pressed this frame.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionDoublePressed(InputActionHandle handle);

        /// <summary>
        ///     Determines whether the specified action is currently long-pressed.
        /// </summary>
        /// <param name="handle">The action handle.</param>
        bool IsActionLongPressed(InputActionHandle handle);
    }
}
