using TKingEngine.Internal.Input.Sink;

using TKingEngine.Modules.Input.State.Axis;
using TKingEngine.Modules.Input.State.Gamepad;
using TKingEngine.Modules.Input.State.Keyboard;
using TKingEngine.Modules.Input.State.Mouse;

namespace TKingEngine.Modules.Input.State
{
    internal interface IInputState : IInputSink
    {
        IKeyboardState Keyboard { get; }
        IMouseState    Mouse    { get; }
        IGamepadState  Gamepad  { get; }
        IAxisState     Axis     { get; }

        void CommitFrame();
        void EndFrame();
    }
}
