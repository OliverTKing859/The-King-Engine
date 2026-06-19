using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Mouse;

namespace TKingEngine.Abstractions.Engine.Module.Input.Action
{
    /// <summary>
    /// Fluent binding builder returned by <see cref="IInputActionMap.Register"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Allows chaining multiple bindings onto a single action:
    /// </para>
    /// <code>
    /// map.Register("Jump", InputActionType.Pressed)
    ///    .AddKey(KeyCode.Space)
    ///    .AddGamepad(GamepadButton.A);
    /// </code>
    /// <para>
    /// Layer: <c>TKingEngine.Abstractions</c>.
    /// Implemented by <c>TKingEngine.Modules.Input.Actions.InputAction</c>.
    /// </para>
    /// </remarks>
    public interface IInputAction
    {
        /// <summary>Adds a keyboard binding.</summary>
        IInputAction AddKey(KeyCode key, params KeyCode[] modifiers);

        /// <summary>Adds a mouse button binding.</summary>
        IInputAction AddMouse(MouseButton button, params MouseButton[] modifiers);

        /// <summary>Adds a gamepad button binding.</summary>
        IInputAction AddGamepad(GamepadButton button, params GamepadButton[] modifiers);

        /// <summary>Adds a gamepad axis binding.</summary>
        IInputAction AddAxis(GamepadAxis axis);
    }
}
