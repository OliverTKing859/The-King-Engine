using TKingEngine.Internal.Input.Sink.Mouse;
using TKingEngine.Internal.Input.Sink.Mouse.Control;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Input.State.Mouse
{
    internal interface IMouseState : IMouseSink, IMouseDeltaControl
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        Vec2F<double> MousePosition { get; }
        Vec2F<double> MouseDelta { get; }
        Vec2F<double> ScrollDelta { get; }

        ulong CurrentMouseButtons { get;}
        ulong PreviousMouseButtons { get;}

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════

        void CommitFrame();
        void EndFrame();
    }
}
