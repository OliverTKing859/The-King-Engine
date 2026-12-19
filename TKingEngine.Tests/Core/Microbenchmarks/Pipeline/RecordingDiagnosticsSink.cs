using TKingEngine.Internal.Core.Diagnostics;

namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

/// <summary>
///     Test double for <see cref="IEngineDiagnosticsSink"/> that delegates to
///     <see cref="EngineDiagnosticsSink"/> for snapshot management and optionally
///     feeds per-frame values into <see cref="FrameLatencySampleCollector"/> instances.
/// </summary>
/// <remarks>
///     Each <see cref="FrameLatencySampleCollector"/> is single-writer: Game thread
///     collectors are written from the Game thread; Render thread collectors from the
///     Render thread. Assign collectors before starting the measured threads.
/// </remarks>
internal sealed class RecordingDiagnosticsSink : IEngineDiagnosticsSink
{
    private readonly EngineDiagnosticsSink _inner = new();
    private static readonly double NsPerMs = 1_000_000.0;

    public EngineDiagnosticsSnapshot Snapshot => _inner.Snapshot;

    // ── Game Thread Collectors (written from Game thread only) ────────────
    public FrameLatencySampleCollector? GameUpdateDurationCollector { get; set; }
    public FrameLatencySampleCollector? GameTickIntervalCollector   { get; set; }
    public FrameLatencySampleCollector? GameWaitDurationCollector   { get; set; }

    // ── Render Thread Collectors (written from Render thread only) ────────
    public FrameLatencySampleCollector? RenderExecDurationCollector { get; set; }  // from PublishRenderSchedule
    public FrameLatencySampleCollector? RenderTickIntervalCollector { get; set; }  // from PublishRenderSchedule
    public FrameLatencySampleCollector? RenderWaitDurationCollector { get; set; }  // from PublishRenderSchedule
    public FrameLatencySampleCollector? HandoffLatencyCollector     { get; set; }  // from PublishRender (new frames only)
    public FrameLatencySampleCollector? FrameAgeCollector           { get; set; }  // from PublishRender (all frames)

    // ── IEngineDiagnosticsSink ────────────────────────────────────────────

    public void PublishRender(
        long frameId, double frameAgeMs, double executeTotalMs,
        int queueDepth, int inFlightFrames, uint width, uint height,
        bool isRepeatedFrame, long skippedGameFrames, double handoffLatencyMs,
        long vertexCount, long indexCount)
    {
        _inner.PublishRender(frameId, frameAgeMs, executeTotalMs,
            queueDepth, inFlightFrames, width, height,
            isRepeatedFrame, skippedGameFrames, handoffLatencyMs,
            vertexCount, indexCount);

        if (!double.IsNaN(frameAgeMs))
            FrameAgeCollector?.Record((long)(frameAgeMs * NsPerMs));

        if (!isRepeatedFrame && !double.IsNaN(handoffLatencyMs))
            HandoffLatencyCollector?.Record((long)(handoffLatencyMs * NsPerMs));
    }

    public void PublishRenderSchedule(
        long opportunitySequence, double tickIntervalMs,
        double waitDurationMs, double executeDurationMs)
    {
        _inner.PublishRenderSchedule(opportunitySequence, tickIntervalMs, waitDurationMs, executeDurationMs);

        if (!double.IsNaN(executeDurationMs))
            RenderExecDurationCollector?.Record((long)(executeDurationMs * NsPerMs));
        if (!double.IsNaN(tickIntervalMs))
            RenderTickIntervalCollector?.Record((long)(tickIntervalMs * NsPerMs));
        if (!double.IsNaN(waitDurationMs))
            RenderWaitDurationCollector?.Record((long)(waitDurationMs * NsPerMs));
    }

    public void PublishGame(
        long updateSequence, double deltaTime, double updateDurationMs,
        long inputSequence, double inputAgeMs, long resizeSequence,
        double tickIntervalMs, double waitDurationMs)
    {
        _inner.PublishGame(updateSequence, deltaTime, updateDurationMs,
            inputSequence, inputAgeMs, resizeSequence, tickIntervalMs, waitDurationMs);

        if (!double.IsNaN(updateDurationMs))
            GameUpdateDurationCollector?.Record((long)(updateDurationMs * NsPerMs));
        if (!double.IsNaN(tickIntervalMs))
            GameTickIntervalCollector?.Record((long)(tickIntervalMs * NsPerMs));
        if (!double.IsNaN(waitDurationMs))
            GameWaitDurationCollector?.Record((long)(waitDurationMs * NsPerMs));
    }

    public void PublishPlatform(
        long updateCallbackSequence, double updateIntervalMs, double updateDurationMs,
        long renderCallbackSequence, double renderIntervalMs, double renderDurationMs,
        long resizeSequence, uint width, uint height)
    {
        _inner.PublishPlatform(updateCallbackSequence, updateIntervalMs, updateDurationMs,
            renderCallbackSequence, renderIntervalMs, renderDurationMs,
            resizeSequence, width, height);
    }
}
