using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Internal.Core.Frame;

/// <summary>Immutable Game-to-Render transfer of prepared frame data.</summary>
internal sealed record FrameContextSnapshot(
    ulong FrameId,
    double DeltaTime,
    double Alpha,
    uint Width,
    uint Height,
    Mat4x4<float> View,
    Mat4x4<float> Projection,
    Mat4x4<float> ViewProjection)
{
    public FrameContext CreateRenderContext()
        => new()
        {
            FrameId = FrameId,
            DeltaTime = DeltaTime,
            Alpha = Alpha,
            Width = Width,
            Height = Height,
            View = View,
            Projection = Projection,
            ViewProjection = ViewProjection
        };

    public static FrameContextSnapshot Capture(FrameContext frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        return new FrameContextSnapshot(
            frame.FrameId,
            frame.DeltaTime,
            frame.Alpha,
            frame.Width,
            frame.Height,
            frame.View,
            frame.Projection,
            frame.ViewProjection);
    }
}
