using TKingEngine.API.Input.Mapping.Axis;
using TKingEngine.API.Input.Mapping.Gamepad;
using TKingEngine.API.Input.Mapping.Keyboard;
using TKingEngine.API.Input.Mapping.Mouse;

namespace TKingEngine.API.Input
{
    public interface IInputBindingBuilder
    {
        IInputBindingBuilder AddKey(params KeyCode[] keys);

        IInputBindingBuilder AddMouse(params MouseButton[] buttons);

        IInputBindingBuilder AddGamepad(params GamepadButton[] buttons);

        IInputBindingBuilder AddAxis(GamepadAxis axis);
    }
}
