namespace TKingEngine.Internal.Core.Diagnostics;

/// <summary>Immutable timing and queue state captured by the render path.</summary>
public readonly record struct RenderDiagnostics(
    long   FrameId,
    double FrameAgeMs,
    double FenceWaitMs,
    double DescriptorResetMs,
    double AcquireMs,
    double RecordingMs,
    double QueueSubmitMs,
    double PresentMs,
    double ExecuteTotalMs,
    int    QueueDepth,
    int    InFlightFrames,
    long   VertexCount,
    long   IndexCount,
    uint   Width,
    uint   Height,
    double TickIntervalMs,
    double WaitDurationMs,
    double ExecutionDurationMs,
    bool   IsRepeatedFrame,
    long   SkippedGameFrames,
    double HandoffLatencyMs
    )
{
    /// <summary>Backward-compatible constructor that defaults the new and optional fields.</summary>
    public RenderDiagnostics(
        long   frameId,
        double frameAgeMs,
        double fenceWaitMs,
        double descriptorResetMs,
        double acquireMs,
        double recordingMs,
        double queueSubmitMs,
        double presentMs,
        double executeTotalMs,
        int    queueDepth,
        int    inFlightFrames,
        uint   width,
        uint   height,
        double tickIntervalMs,
        double waitDurationMs,
        double executionDurationMs
        )
        : this(frameId, frameAgeMs, fenceWaitMs, descriptorResetMs, acquireMs,
               recordingMs, queueSubmitMs, presentMs, executeTotalMs,
               queueDepth, inFlightFrames, 0L, 0L, width, height,
               tickIntervalMs, waitDurationMs, executionDurationMs,
               false, 0, double.NaN
        )
    {
    }

    public static RenderDiagnostics Empty => new(
        0, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN,
        double.NaN, double.NaN, double.NaN, 0, 0, 0L, 0L, 0, 0,
        double.NaN, double.NaN, double.NaN, false, 0, double.NaN
        );
}
