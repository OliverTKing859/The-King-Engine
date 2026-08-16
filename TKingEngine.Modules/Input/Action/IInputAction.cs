using TKingEngine.API.Input.Action.Type;
using TKingEngine.API.Input.Mapping.Axis;
using TKingEngine.API.Input.Mapping.Gamepad;
using TKingEngine.API.Input.Mapping.Keyboard;
using TKingEngine.API.Input.Mapping.Mouse;

using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Action
{
    internal interface IInputAction
    {
        string Name          { get; }
        InputActionType Type { get; }

        bool Consumed        { get; }
        bool IsHeld          { get; }
        bool JustPressed     { get; }
        bool JustReleased    { get; }
        bool IsDoublePressed { get; }
        bool IsLongPressed   { get; }

        void AddKey(params     KeyCode[]       keys);
        void AddMouse(params   MouseButton[]   buttons);
        void AddGamepad(params GamepadButton[] buttons);
        void AddAxis(          GamepadAxis     axis);

        void Consume();
        void Reset();
        void Evaluate(IInputAnalyzer analyzer);
    }
}