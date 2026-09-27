namespace TKingEngine.Internal.Core.Diagnostics;

/// <summary>Internal bridge for structured runtime diagnostics consumers.</summary>
public interface IEngineDiagnosticsSink
{
    void PublishRender(
        long frameId,
        double frameAgeMs,
        double executeTotalMs,
        int queueDepth,
        int inFlightFrames,
        uint width,
        uint height);

    void PublishRenderSchedule(
        long opportunitySequence,
        double tickIntervalMs,
        double waitDurationMs,
        double executeDurationMs);

    void PublishGame(
        long updateSequence,
        double deltaTime,
        double updateDurationMs,
        long inputSequence,
        double inputAgeMs,
        long resizeSequence,
        double tickIntervalMs,
        double waitDurationMs);

    void PublishPlatform(
        long updateCallbackSequence,
        double updateIntervalMs,
        double updateDurationMs,
        long renderCallbackSequence,
        double renderIntervalMs,
        double renderDurationMs,
        long resizeSequence,
        uint width,
        uint height);
}
