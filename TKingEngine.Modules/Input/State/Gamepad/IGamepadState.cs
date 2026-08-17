using TKingEngine.Internal.Input.Sink.Gamepad;

namespace TKingEngine.Modules.Input.State.Gamepad
{
    internal interface IGamepadState : IGamepadSink
    {
        ulong CurrentGamepadButtons { get; }

        ulong PreviousGamepadButtons { get; }

        void CommitFrame();
        void EndFrame();
    }
}
