using TKingEngine.Internal.Input.Sink.Axis;

namespace TKingEngine.Modules.Input.State.Axis
{
    internal interface IAxisState : IAxisSink
    {
        ReadOnlySpan<double> Axes { get; }

        void CommitFrame();
        void EndFrame();
    }
}
