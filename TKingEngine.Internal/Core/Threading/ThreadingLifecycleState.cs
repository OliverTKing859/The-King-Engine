namespace TKingEngine.Internal.Core.Threading;

/// <summary>Lifecycle state of one engine threading context.</summary>
public enum ThreadingLifecycleState
{
    Created = 0,
    Starting = 1,
    Running = 2,
    Stopping = 3,
    Stopped = 4,
    Disposed = 5
}
