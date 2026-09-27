namespace TKingEngine.Infrastructure.ImGui.Diagnostics;

/// <summary>Immutable timing and queue state captured by the render path.</summary>
public readonly record struct RenderDiagnostics(
    long FrameId,
    double FrameAgeMs,
    double FenceWaitMs,
    double DescriptorResetMs,
    double AcquireMs,
    double RecordingMs,
    double QueueSubmitMs,
    double PresentMs,
    double ExecuteTotalMs,
    int QueueDepth,
    int InFlightFrames,
    uint Width,
    uint Height,
    double TickIntervalMs,
    double WaitDurationMs,
    double ExecutionDurationMs)
{
    public static RenderDiagnostics Empty => new(
        0, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN,
        double.NaN, double.NaN, double.NaN, 0, 0, 0, 0, double.NaN, double.NaN, double.NaN);
}
