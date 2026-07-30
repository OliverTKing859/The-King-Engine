using TKingEngine.Abstractions.Module.Input.Action.Type;

namespace TKingEngine.Abstractions.Module.Input.Action
{
    /// <summary>
    ///     🤝 Registration interface for managing and declaring grouped input action bindings.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as the bootstrap interface for registering semantic action names,
    ///         configuring their activation types, and toggling entire input maps.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputAction"/>
    ///         <seealso cref="InputActionType"/>
    ///     </para>
    /// </remarks>
    public interface IInputActionMap
    {
        /// <summary>📄 Unique identifier name of this action map.</summary>
        string Name { get; }

        /// <summary>
        ///     📜 Registers a new action within this map and returns a binding builder.
        /// </summary>
        /// <param name="actionName">📄 <i>Unique action name within this map.</i></param>
        /// <param name="actionType">🏷️ <i>Behavioral activation model for the action.</i></param>
        /// <returns>🤝 <i>Fluent interface for registering physical device bindings.</i></returns>
        IInputAction Register(
            string          actionName,
            InputActionType actionType
        );

        /// <summary>
        ///     🔼 Enables this action map for active frame evaluation.
        /// </summary>
        void Enable();

        /// <summary>
        ///     🔽 Disables this action map to bypass evaluation.
        /// </summary>
        void Disable();

        /// <summary>
        ///     🎚️ Explicitly sets whether this action map is enabled for evaluation.
        /// </summary>
        /// <param name="value">🚩 <i>True to enable evaluation; false to disable.</i></param>
        void SetEnabled(bool value);
    }
}
