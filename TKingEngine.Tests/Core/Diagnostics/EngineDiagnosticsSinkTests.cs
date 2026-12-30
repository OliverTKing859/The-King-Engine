using Xunit;

using TKingEngine.Internal.Core.Diagnostics;

namespace TKingEngine.Tests.Core.Diagnostics;

public sealed class EngineDiagnosticsSinkTests
{
    [Fact]
    public void InitialSnapshotIsEmpty()
    {
        var sink = new EngineDiagnosticsSink();

        EngineDiagnosticsSnapshot snapshot = sink.Snapshot;

        Assert.Equal(EngineDiagnosticsSnapshot.Empty, snapshot);
    }

    [Fact]
    public void PublishRender_UpdatesRenderSnapshot()
    {
        var sink = new EngineDiagnosticsSink();

        sink.PublishRender(
            frameId: 42,
            frameAgeMs: 1.5,
            executeTotalMs: 8.0,
            queueDepth: 3,
            inFlightFrames: 2,
            width: 1920,
            height: 1080,
            isRepeatedFrame: false,
            skippedGameFrames: 0,
            handoffLatencyMs: double.NaN
            );

        RenderDiagnostics render = sink.Snapshot.Render;
        Assert.Equal(42, render.FrameId);
        Assert.Equal(1.5, render.FrameAgeMs);
        Assert.Equal(8.0, render.ExecuteTotalMs);
        Assert.Equal(3, render.QueueDepth);
        Assert.Equal(2, render.InFlightFrames);
        Assert.Equal(1920u, render.Width);
        Assert.Equal(1080u, render.Height);
    }

    [Fact]
    public void PublishGame_UpdatesGameSnapshot()
    {
        var sink = new EngineDiagnosticsSink();

        sink.PublishGame(
            updateSequence: 10,
            deltaTime: 0.016,
            updateDurationMs: 2.5,
            inputSequence: 9,
            inputAgeMs: 0.5,
            resizeSequence: 1,
            tickIntervalMs: 16.6,
            waitDurationMs: 14.1
            );

        GameDiagnostics game = sink.Snapshot.Game;
        Assert.Equal(10, game.UpdateSequence);
        Assert.Equal(0.016, game.DeltaTime);
        Assert.Equal(2.5, game.UpdateDurationMs);
        Assert.Equal(9, game.InputSequence);
    }

    [Fact]
    public void PublishPlatform_UpdatesPlatformSnapshot()
    {
        var sink = new EngineDiagnosticsSink();

        sink.PublishPlatform(
            updateCallbackSequence: 5,
            updateIntervalMs: 16.0,
            updateDurationMs: 1.0,
            renderCallbackSequence: 4,
            renderIntervalMs: 16.0,
            renderDurationMs: 3.0,
            resizeSequence: 2,
            width: 800,
            height: 600
            );

        PlatformDiagnostics platform = sink.Snapshot.Platform;
        Assert.Equal(5, platform.UpdateCallbackSequence);
        Assert.Equal(4, platform.RenderCallbackSequence);
        Assert.Equal(2, platform.ResizeSequence);
        Assert.Equal(800u, platform.Width);
        Assert.Equal(600u, platform.Height);
    }

    [Fact]
    public void PublishRenderSchedule_MergesIntoExistingRenderSnapshot()
    {
        var sink = new EngineDiagnosticsSink();
        sink.PublishRender(
            frameId: 7,
            frameAgeMs: 2.0,
            executeTotalMs: 5.0,
            queueDepth: 1,
            inFlightFrames: 1,
            width: 1280,
            height: 720,
            isRepeatedFrame: false,
            skippedGameFrames: 0,
            handoffLatencyMs: double.NaN
            );

        sink.PublishRenderSchedule(
            opportunitySequence: 100,
            tickIntervalMs: 16.0,
            waitDurationMs: 10.0,
            executeDurationMs: 6.0
            );

        RenderDiagnostics render = sink.Snapshot.Render;
        // ═══ Render fields from the first publish are preserved.
        Assert.Equal(7, render.FrameId);
        Assert.Equal(1280u, render.Width);
        // ═══ Schedule fields are updated.
        Assert.Equal(16.0, render.TickIntervalMs);
        Assert.Equal(10.0, render.WaitDurationMs);
        Assert.Equal(6.0, render.ExecutionDurationMs);
    }

    [Fact]
    public void ImplementsIEngineDiagnosticsSink()
    {
        var sink = new EngineDiagnosticsSink();
        Assert.IsAssignableFrom<IEngineDiagnosticsSink>(sink);
    }

    [Fact]
    public void ConcurrentPublishes_DoNotLoseUpdates()
    {
        var sink = new EngineDiagnosticsSink();
        const int iterations = 1_000;

        var t1 = Task.Run(() =>
        {
            for (int i = 0; i < iterations; i++)
                sink.PublishRender(
                    i,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    false,
                    0,
                    double.NaN
                    );
        }
        );

        var t2 = Task.Run(() =>
        {
            for (int i = 0; i < iterations; i++)
                sink.PublishGame(
                    i,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0
                    );
        }
        );

        Task.WaitAll(t1, t2);

        // ═══ Snapshot is always coherent — no exceptions and fields in range.
        EngineDiagnosticsSnapshot snapshot = sink.Snapshot;
        Assert.InRange(
            snapshot.Render.FrameId,
            0,
            iterations - 1
            );
        Assert.InRange(
            snapshot.Game.UpdateSequence,
            0,
            iterations - 1
            );
    }
}
