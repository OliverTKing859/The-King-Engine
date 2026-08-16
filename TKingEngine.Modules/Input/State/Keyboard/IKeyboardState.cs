using TKingEngine.Internal.Input.Sink.Keyboard;

namespace TKingEngine.Modules.Input.State.Keyboard
{
    internal interface IKeyboardState : IKeyboardSink
    {
        bool GetCurrentKey(int index);
        bool GetPreviousKey(int index);

        void CommitFrame();
        void EndFrame();
    }
}
