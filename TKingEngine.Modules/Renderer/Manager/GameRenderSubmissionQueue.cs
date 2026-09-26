using System.Threading.Channels;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Renderer.Submission;

namespace TKingEngine.Modules.Renderer.Manager;

/// <summary>Bounded, one-way Game-to-render handoff for immutable draw submissions.</summary>
internal sealed class GameRenderSubmissionQueue
{
    private readonly IEngineThreadingContext threading;
    private readonly Channel<RenderSubmission> channel;

    public GameRenderSubmissionQueue(IEngineThreadingContext threading, int capacity = 8192)
    {
        this.threading = threading ?? throw new ArgumentNullException(nameof(threading));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        channel = Channel.CreateBounded<RenderSubmission>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true,
            AllowSynchronousContinuations = false
        });
    }

    public bool TryWrite(RenderSubmission submission)
    {
        threading.RequireRole(ThreadRole.Game);

        if (threading.CancellationToken.IsCancellationRequested)
            return false;

        return channel.Writer.TryWrite(submission);
    }

    public bool TryRead(out RenderSubmission? submission)
    {
        threading.RequireRole(ThreadRole.Render);
        return channel.Reader.TryRead(out submission);
    }

    public void Complete() => channel.Writer.TryComplete();

    public void DiscardPending()
    {
        while (channel.Reader.TryRead(out _)) { }
    }
}
