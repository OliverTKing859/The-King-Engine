using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

namespace TKingEngine.API.Module.Input
{
    public interface IInputBindingBuilder
    {
        IInputBindingBuilder AddKey(params KeyCode[] keys);

        IInputBindingBuilder AddMouse(params MouseButton[] buttons);

        IInputBindingBuilder AddGamepad(params GamepadButton[] buttons);

        IInputBindingBuilder AddAxis(GamepadAxis axis);
    }
}
