using System.Threading.Channels;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Renderer.Submission;

namespace TKingEngine.Modules.Renderer.Manager;

/// <summary>Bounded, one-way Game-to-Render handoff for complete immutable frames.</summary>
internal sealed class RenderFrameQueue
{
    private const int DefaultFrameCapacity = 3;
    private readonly IEngineThreadingContext threading;
    private readonly Channel<RenderFrame> channel;
    private int isCompleted;
    private int depth;

    public RenderFrameQueue(IEngineThreadingContext threading, int capacity = DefaultFrameCapacity)
    {
        this.threading = threading ?? throw new ArgumentNullException(nameof(threading));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        channel = Channel.CreateBounded<RenderFrame>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true,
            AllowSynchronousContinuations = false
        });
    }

    public FrameQueueWriteResult TryWrite(RenderFrame frame)
    {
        threading.RequireRole(ThreadRole.Game);
        ArgumentNullException.ThrowIfNull(frame);

        if (threading.CancellationToken.IsCancellationRequested ||
            Volatile.Read(ref isCompleted) != 0)
            return FrameQueueWriteResult.Stopping;

        if (!channel.Writer.TryWrite(frame))
            return FrameQueueWriteResult.Full;

        Interlocked.Increment(ref depth);
        frame.MarkQueued();
        frame.SetState(RenderFrameState.Queued);
        return FrameQueueWriteResult.Accepted;
    }

    public bool TryRead(out RenderFrame? frame)
    {
        threading.RequireRole(ThreadRole.Render);
        if (!channel.Reader.TryRead(out frame))
            return false;

        Interlocked.Decrement(ref depth);
        frame!.MarkAcquired();
        frame!.SetState(RenderFrameState.Acquired);
        return true;
    }

    internal int Depth => Volatile.Read(ref depth);

    public void Complete()
    {
        Interlocked.Exchange(ref isCompleted, 1);
        channel.Writer.TryComplete();
    }

    public void DiscardPending()
    {
        while (channel.Reader.TryRead(out _))
            Interlocked.Decrement(ref depth);
    }
}

internal enum FrameQueueWriteResult
{
    Accepted,
    Full,
    Stopping
}
