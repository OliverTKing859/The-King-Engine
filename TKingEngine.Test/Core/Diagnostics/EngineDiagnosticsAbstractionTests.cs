using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.UI.Manager;
using Xunit;

namespace TKingEngine.Test.Core.Diagnostics;

/// <summary>
///     Verifies that the UI manager depends on the <see cref="IEngineDiagnosticsSink"/>
///     abstraction rather than the concrete <see cref="EngineDiagnosticsSink"/> implementation.
/// </summary>
public sealed class EngineDiagnosticsAbstractionTests
{
    // ════════════════════════════════════════════════════════════════════════════════
    // INTERFACE CONTRACT
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void IEngineDiagnosticsSink_ExposesSnapshotProperty()
    {
        // The Snapshot property must be on the interface, not just on the concrete class.
        IEngineDiagnosticsSink sink = new EngineDiagnosticsSink();

        EngineDiagnosticsSnapshot snapshot = sink.Snapshot;

        Assert.Equal(EngineDiagnosticsSnapshot.Empty, snapshot);
    }

    [Fact]
    public void IEngineDiagnosticsSink_SnapshotReflectsPublishedData()
    {
        IEngineDiagnosticsSink sink = new EngineDiagnosticsSink();

        sink.PublishRender(
            frameId: 7,
            frameAgeMs: 1.0,
            executeTotalMs: 2.0,
            queueDepth: 3,
            inFlightFrames: 1,
            width: 1280,
            height: 720,
            isRepeatedFrame: false,
            skippedGameFrames: 0,
            handoffLatencyMs: double.NaN);

        Assert.Equal(7, sink.Snapshot.Render.FrameId);
        Assert.Equal(1280u, sink.Snapshot.Render.Width);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // UIManager ACCEPTS INTERFACE, NOT CONCRETE CLASS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void UIManager_BindDiagnosticsSink_AcceptsInterfaceImplementation()
    {
        // Arrange: stub implementing only the interface.
        var manager = new UIManager();
        IEngineDiagnosticsSink stub = new StubDiagnosticsSink();

        // Act + Assert: must not throw.
        manager.BindDiagnosticsSink(stub);
    }

    [Fact]
    public void UIManager_BindDiagnosticsSink_AcceptsConcreteEngineDiagnosticsSink()
    {
        // The concrete class must still be accepted (it implements the interface).
        var manager  = new UIManager();
        var concrete = new EngineDiagnosticsSink();

        manager.BindDiagnosticsSink(concrete);
    }

    [Fact]
    public void UIManager_BindDiagnosticsSink_RejectsNull()
    {
        var manager = new UIManager();

        Assert.Throws<ArgumentNullException>(
            () => manager.BindDiagnosticsSink(null!));
    }

    [Fact]
    public void UIManager_BindDiagnosticsSink_RejectsDuplicateBinding()
    {
        var manager = new UIManager();
        manager.BindDiagnosticsSink(new StubDiagnosticsSink());

        Assert.Throws<InvalidOperationException>(
            () => manager.BindDiagnosticsSink(new StubDiagnosticsSink()));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // STUB
    // ════════════════════════════════════════════════════════════════════════════════

    private sealed class StubDiagnosticsSink : IEngineDiagnosticsSink
    {
        public EngineDiagnosticsSnapshot Snapshot => EngineDiagnosticsSnapshot.Empty;

        public void PublishRender(long frameId, double frameAgeMs, double executeTotalMs,
            int queueDepth, int inFlightFrames, uint width, uint height,
            bool isRepeatedFrame, long skippedGameFrames, double handoffLatencyMs,
            long vertexCount, long indexCount) { }

        public void PublishRenderSchedule(long opportunitySequence, double tickIntervalMs,
            double waitDurationMs, double executeDurationMs) { }

        public void PublishGame(long updateSequence, double deltaTime, double updateDurationMs,
            long inputSequence, double inputAgeMs, long resizeSequence,
            double tickIntervalMs, double waitDurationMs) { }

        public void PublishPlatform(long updateCallbackSequence, double updateIntervalMs,
            double updateDurationMs, long renderCallbackSequence, double renderIntervalMs,
            double renderDurationMs, long resizeSequence, uint width, uint height) { }
    }
}
