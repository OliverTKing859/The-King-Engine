using TKingEngine.Internal.Core.Frame;

namespace TKingEngine.Modules.Renderer.Submission;

/// <summary>Immutable, frame-owned render work transferred from Game to Render.</summary>
internal sealed class RenderFrame
{
    public RenderFrame(
        FrameContextSnapshot context,
        IReadOnlyList<RenderSubmission> submissions)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(submissions);

        Context = context;
        Submissions = Array.AsReadOnly(submissions.ToArray());
    }

    public ulong FrameId => Context.FrameId;

    public FrameContextSnapshot Context { get; }

    public IReadOnlyList<RenderSubmission> Submissions { get; }

    public RenderFrameState State { get; private set; } = RenderFrameState.Created;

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
