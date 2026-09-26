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

    public FrameQueueWriteResult Write(RenderFrame frame)
    {
        threading.RequireRole(ThreadRole.Game);
        ArgumentNullException.ThrowIfNull(frame);

        FrameQueueWriteResult immediate = TryWrite(frame);
        if (immediate != FrameQueueWriteResult.Full)
            return immediate;

        try
        {
            channel.Writer.WriteAsync(frame, threading.CancellationToken)
                .AsTask()
                .GetAwaiter()
                .GetResult();
            return FrameQueueWriteResult.Accepted;
        }
        catch (OperationCanceledException)
        {
            return FrameQueueWriteResult.Stopping;
        }
        catch (ChannelClosedException)
        {
            return FrameQueueWriteResult.Stopping;
        }
    }

    public FrameQueueWriteResult TryWrite(RenderFrame frame)
    {
        threading.RequireRole(ThreadRole.Game);
        ArgumentNullException.ThrowIfNull(frame);

        if (threading.CancellationToken.IsCancellationRequested ||
            Volatile.Read(ref isCompleted) != 0)
            return FrameQueueWriteResult.Stopping;

        return channel.Writer.TryWrite(frame)
            ? FrameQueueWriteResult.Accepted
            : FrameQueueWriteResult.Full;
    }

    public bool TryRead(out RenderFrame? frame)
    {
        threading.RequireRole(ThreadRole.Render);
        return channel.Reader.TryRead(out frame);
    }

    public void Complete()
    {
        Interlocked.Exchange(ref isCompleted, 1);
        channel.Writer.TryComplete();
    }

    public void DiscardPending()
    {
        while (channel.Reader.TryRead(out _)) { }
    }
}

internal enum FrameQueueWriteResult
{
    Accepted,
    Full,
    Stopping
}
