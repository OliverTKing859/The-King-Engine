using TKingEngine.Internal.Composition;

namespace TKingEngine.Internal.Core.Diagnostics;

/// <summary>
///     Internal bridge for structured runtime diagnostics. Producers publish data through
///     the Publish* methods; consumers read the latest immutable snapshot through
///     <see cref="Snapshot"/>.
/// </summary>
[ModuleContractPolicy("Engine", "Renderer", "UserInterface")]
public interface IEngineDiagnosticsSink
{
    /// <summary>Returns the latest immutable snapshot of all engine diagnostics.</summary>
    EngineDiagnosticsSnapshot Snapshot { get; }

    void PublishRender(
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
        );

    void PublishRenderSchedule(
        long   opportunitySequence,
        double tickIntervalMs,
        double waitDurationMs,
        double executeDurationMs
        );

    void PublishGame(
        long   updateSequence,
        double deltaTime,
        double updateDurationMs,
        long   inputSequence,
        double inputAgeMs,
        long   resizeSequence,
        double tickIntervalMs,
        double waitDurationMs
        );

    void PublishPlatform(
        long   updateCallbackSequence,
        double updateIntervalMs,
        double updateDurationMs,
        long   renderCallbackSequence,
        double renderIntervalMs,
        double renderDurationMs,
        long   resizeSequence,
        uint   width,
        uint   height
        );
}
