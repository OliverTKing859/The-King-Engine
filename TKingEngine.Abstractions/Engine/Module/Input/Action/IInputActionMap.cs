using TKingEngine.Abstractions.Engine.Module.Input.Action.Type;

namespace TKingEngine.Abstractions.Engine.Module.Input.Action
{
    /// <summary>
    /// Represents a named group of input actions used for registration.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="IInputActionMap"/> is the registration-facing view of an action map.
    /// It intentionally exposes only what the game layer needs during bootstrap:
    /// registering actions and binding them to input devices.
    /// </para>
    ///
    /// <para>
    /// Example usage:
    /// </para>
    ///
    /// <code>
    /// IInputActionMap map = context.InputRegistry.CreateMap("Gameplay", priority: 50);
    ///
    /// map.Register("Jump", InputActionType.Pressed)
    ///    .AddKey(KeyCode.Space)
    ///    .AddGamepad(GamepadButton.A);
    ///
    /// map.Register("Attack", InputActionType.Pressed)
    ///    .AddMouse(MouseButton.Left);
    /// </code>
    ///
    /// <para>
    /// Layer: <c>TKingEngine.Abstractions</c>.
    /// Implemented by <c>TKingEngine.Modules.Input.Actions.InputActionMap</c>.
    /// </para>
    /// </remarks>
    public interface IInputActionMap
    {
        /// <summary>
        /// The unique name of this action map.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Registers a new action in this map and returns a fluent builder
        /// for attaching input bindings.
        /// </summary>
        /// <param name="actionName">Unique action name within this map.</param>
        /// <param name="actionType">Defines how the action behaves (Pressed, Held, Released, etc.).</param>
        /// <returns>
        /// A fluent <see cref="IInputAction"/> for chaining binding calls.
        /// </returns>
        IInputAction Register(string actionName, InputActionType actionType);

        /// <summary>
        /// Enables this action map for evaluation in the input pipeline.
        /// </summary>
        void Enable();

        /// <summary>
        /// Disables this action map, excluding it from evaluation.
        /// </summary>
        void Disable();

        /// <summary>
        /// Explicitly sets the enabled state of this map.
        /// </summary>
        /// <param name="value">New state value.</param>
        void SetEnabled(bool value);
    }
}
