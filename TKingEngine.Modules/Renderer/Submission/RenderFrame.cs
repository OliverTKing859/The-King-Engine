using System.Diagnostics;

using TKingEngine.Internal.Core.Frame;

namespace TKingEngine.Modules.Renderer.Submission;

/// <summary>Immutable, frame-owned render work transferred from Game to Render.</summary>
internal sealed class RenderFrame
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public ulong UpdateSequence => Context.UpdateSequence;
    public ulong RenderFrameId { get; internal set; }

    public FrameContextSnapshot Context { get; }

    public IReadOnlyList<RenderSubmission> Submissions { get; }

    public RenderFrameState State { get; private set; } = RenderFrameState.Created;

    internal long CreatedTimestamp { get; }

    internal long? QueuedTimestamp { get; private set; }

    internal long? AcquiredTimestamp { get; private set; }

    internal long? RecordingTimestamp { get; private set; }

    internal long? SubmittedTimestamp { get; private set; }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public RenderFrame(
        FrameContextSnapshot            context,
        IReadOnlyList<RenderSubmission> submissions
        )
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(submissions);

        Context          = context;
        Submissions      = submissions;
        CreatedTimestamp = Stopwatch.GetTimestamp();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // STATE TRACKING
    // ════════════════════════════════════════════════════════════════════════════════
    internal void MarkQueued() => QueuedTimestamp = Stopwatch.GetTimestamp();

    internal void MarkAcquired() => AcquiredTimestamp = Stopwatch.GetTimestamp();

    internal void MarkRecording() => RecordingTimestamp = Stopwatch.GetTimestamp();

    internal void MarkSubmitted() => SubmittedTimestamp = Stopwatch.GetTimestamp();

    internal void SetState(RenderFrameState state)
        => State = state;
}

internal enum RenderFrameState
{
    Created,
    Queued,
    Acquired,
    Recording,
    Submitted,
    InFlight,
    Retired,
    Superseded
}
