using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Internal.Core.Frame;

/// <summary>Immutable Game-to-Render transfer of prepared frame data.</summary>
public sealed record FrameContextSnapshot(
    ulong         UpdateSequence,
    double        DeltaTime,
    double        Alpha,
    uint          Width,
    uint          Height,
    Mat4x4<float> View,
    Mat4x4<float> Projection,
    Mat4x4<float> ViewProjection
    )
{
    public long DiagnosticUpdateSequence { get; init; }
    public long DiagnosticInputSequence { get; init; }
    public long DiagnosticResizeSequence { get; init; }

    public FrameContext CreateRenderContext()
        => new()
        {
            UpdateSequence = UpdateSequence,
            DeltaTime = DeltaTime,
            Alpha = Alpha,
            Width = Width,
            Height = Height,
            View = View,
            Projection = Projection,
            ViewProjection = ViewProjection,
            DiagnosticUpdateSequence = DiagnosticUpdateSequence,
            DiagnosticInputSequence = DiagnosticInputSequence,
            DiagnosticResizeSequence = DiagnosticResizeSequence
        };

    public static FrameContextSnapshot Capture(FrameContext frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        return new FrameContextSnapshot(
            frame.UpdateSequence,
            frame.DeltaTime,
            frame.Alpha,
            frame.Width,
            frame.Height,
            frame.View,
            frame.Projection,
            frame.ViewProjection
            )
        {
            DiagnosticUpdateSequence = frame.DiagnosticUpdateSequence,
            DiagnosticInputSequence = frame.DiagnosticInputSequence,
            DiagnosticResizeSequence = frame.DiagnosticResizeSequence
        };
    }
}
