namespace TKingEngine.Internal.Core.Diagnostics;

/// <summary>
///     Thread-safe diagnostics sink that collects runtime diagnostics from producers
///     and exposes them as immutable snapshots to consumers.
///     Owns the underlying <see cref="EngineDiagnosticsStore"/> and has no dependency
///     on any UI, renderer, or graphics subsystem.
/// </summary>
public sealed class EngineDiagnosticsSink : IEngineDiagnosticsSink
{
    private readonly EngineDiagnosticsStore _store = new();

    /// <summary>Returns the latest immutable snapshot of all engine diagnostics.</summary>
    public EngineDiagnosticsSnapshot Snapshot => _store.Snapshot;

    // ════════════════════════════════════════════════════════════════════════════════
    // IEngineDiagnosticsSink
    // ════════════════════════════════════════════════════════════════════════════════
    public void PublishRender(
        long   frameId,
        double frameAgeMs,
        double executeTotalMs,
        int    queueDepth,
        int    inFlightFrames,
        uint   width,
        uint   height,
        bool   isRepeatedFrame,
        long   skippedGameFrames,
        double handoffLatencyMs,
        long   vertexCount = 0L,
        long   indexCount  = 0L
        )
    {
        _store.PublishRender(new RenderDiagnostics(
            frameId, frameAgeMs,
            double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN,
            executeTotalMs, queueDepth, inFlightFrames, vertexCount, indexCount, width, height,
            double.NaN, double.NaN, double.NaN,
            isRepeatedFrame, skippedGameFrames, handoffLatencyMs
            )
        );
    }

    public void PublishRenderSchedule(
        long   opportunitySequence,
        double tickIntervalMs,
        double waitDurationMs,
        double executeDurationMs
        )
    {
        RenderDiagnostics previous = _store.Snapshot.Render;
        _store.PublishRender(previous with
        {
            TickIntervalMs      = tickIntervalMs,
            WaitDurationMs      = waitDurationMs,
            ExecutionDurationMs = executeDurationMs
        }
        );
    }

    public void PublishGame(
        long   updateSequence,
        double deltaTime,
        double updateDurationMs,
        long   inputSequence,
        double inputAgeMs,
        long   resizeSequence,
        double tickIntervalMs,
        double waitDurationMs
        )
    {
        _store.PublishGame(new GameDiagnostics(
            updateSequence, deltaTime, updateDurationMs,
            inputSequence, inputAgeMs, resizeSequence,
            tickIntervalMs, waitDurationMs
            )
        );
    }

    public void PublishPlatform(
        long   updateCallbackSequence,
        double updateIntervalMs,
        double updateDurationMs,
        long   renderCallbackSequence,
        double renderIntervalMs,
        double renderDurationMs,
        long   resizeSequence,
        uint   width,
        uint   height
        )
    {
        _store.PublishPlatform(new PlatformDiagnostics(
            updateCallbackSequence, updateIntervalMs, updateDurationMs,
            renderCallbackSequence, renderIntervalMs, renderDurationMs,
            resizeSequence, width, height
            )
        );
    }
}
