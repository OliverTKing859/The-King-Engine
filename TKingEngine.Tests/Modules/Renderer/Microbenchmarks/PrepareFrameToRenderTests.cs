using Xunit;
using Xunit.Abstractions;

using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Threading;

using TKingEngine.Infrastructure.Logger;

using TKingEngine.Modules.Renderer.Manager;
using TKingEngine.Modules.Time.State;

using TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

namespace TKingEngine.Tests.Modules.Renderer.Microbenchmarks;

/// <summary>
///     Tests for PrepareFrame → Render handoff latency and cross-thread frame tracking.
/// </summary>
[Collection("Microbenchmarks")]
public sealed class PrepareFrameToRenderTests
{
    private const int TotalSamples  = 300;
    private const int WarmupSamples = 100;

    private readonly ITestOutputHelper _output;
    public PrepareFrameToRenderTests(ITestOutputHelper output) => _output = output;

    // ═══ Deterministic handoff latency correctness

    [Fact]
    public void NewFrame_HandoffLatencyMs_IsRecordedOnFirstRender()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        var diag    = new RecordingDiagnosticsSink();
        var manager = BuildManager(threading, diag);

        try
        {
            using (threading.EnterRole(ThreadRole.Game))
                manager.PrepareFrame(MakeFrame(1));

            using (threading.EnterRole(ThreadRole.Render))
                manager.Render();

            RenderDiagnostics d = diag.Snapshot.Render;
            Assert.False(d.IsRepeatedFrame);
            Assert.False(double.IsNaN(d.HandoffLatencyMs), "New frame must have a real HandoffLatencyMs.");
            Assert.True(d.HandoffLatencyMs >= 0.0);
        }

        finally
        {
            using (threading.EnterRole(ThreadRole.Render))
                manager.Dispose();
            threading.Dispose();
        }
    }

    [Fact]
    public void RepeatedRender_HandoffLatencyMs_IsNaN()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        var diag    = new RecordingDiagnosticsSink();
        var manager = BuildManager(threading, diag);

        try
        {
            using (threading.EnterRole(ThreadRole.Game))
                manager.PrepareFrame(MakeFrame(1));

            using (threading.EnterRole(ThreadRole.Render))
                manager.Render();  // first
            using (threading.EnterRole(ThreadRole.Render))
                manager.Render();  // repeat

            RenderDiagnostics d = diag.Snapshot.Render;
            Assert.True(d.IsRepeatedFrame);
            Assert.True(double.IsNaN(d.HandoffLatencyMs), "Repeated render must have NaN HandoffLatencyMs.");
        }

        finally
        {
            using (threading.EnterRole(ThreadRole.Render))
                manager.Dispose();
            threading.Dispose();
        }
    }

    [Fact]
    public void NewFrame_FrameAgeMs_ReflectsActualGameFrameAge()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        var diag    = new RecordingDiagnosticsSink();
        var manager = BuildManager(threading, diag);

        try
        {
            using (threading.EnterRole(ThreadRole.Game))
                manager.PrepareFrame(MakeFrame(1));

            System.Threading.Thread.Sleep(5);  // ensure measurable age

            using (threading.EnterRole(ThreadRole.Render))
                manager.Render();

            RenderDiagnostics d = diag.Snapshot.Render;
            Assert.True(d.FrameAgeMs >= 4.0,
                $"FrameAgeMs should be ≥4ms after a 5ms delay, got {d.FrameAgeMs:F3}ms."
            );
        }

        finally
        {
            using (threading.EnterRole(ThreadRole.Render))
                manager.Dispose();
            threading.Dispose();
        }
    }

    // ═══ Integration: Handoff latency distribution (SYNTHETIC)

    [Fact]
    public void Measure_HandoffLatency_Distribution_Synthetic()
    {
        var handoffCollector = new FrameLatencySampleCollector(TotalSamples);
        using var readySignal = new ManualResetEventSlim(false);
        handoffCollector.OnFull = () => readySignal.Set();

        var diag = new RecordingDiagnosticsSink
        {
            HandoffLatencyCollector = handoffCollector,
        };

        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        var lifecycle = new EngineLifecycle(new NullLogger());
        lifecycle.BindThreadingContext(threading);

        var manager = BuildManager(threading, diag);
        lifecycle.RegisterRender(manager);
        lifecycle.RegisterFramePreparer(manager);

        var time      = new TimeState(1.0 / 500.0);
        var context   = new EngineContext(
            new EventBus(),
            time,
            time,
            time
            );
        using var gameRuntime = new GameThreadRuntime(
            threading,
            lifecycle,
            context,
            time,
            new NullLogger(),
            diag
            );
        using var renderRuntime = new RenderThreadRuntime(
            threading,
            lifecycle,
            new NullLogger(),
            diag
            );

        renderRuntime.BindPresentationHandler(_ => { });
        renderRuntime.Configure(manager.Dispose);
        renderRuntime.ConfigureRate(500.0);
        gameRuntime.Configure(
            () => { },
            _ => { },
            _ => { },
            () => { }
            );

        try
        {
            gameRuntime.Start();
            renderRuntime.Start();
            using (threading.EnterRole(ThreadRole.Platform))
            {
                renderRuntime.StartRuntime();
                gameRuntime.StartRuntime(new Vec2I<int>(1280, 720));
            }

            bool completed = readySignal.Wait(TimeSpan.FromSeconds(30));
            Assert.True(completed, "Pipeline did not collect enough handoff samples within 30 seconds.");
        }

        finally
        {
            threading.BeginShutdown();
            gameRuntime.StopAndJoin();
            renderRuntime.StopAndJoin();
        }

        var report = handoffCollector.ComputeReport(WarmupSamples);
        _output.WriteLine(report.Format(
            "PrepareFrame→Render HandoffLatency (elapsed ms) SYNTHETIC — net10.0 Release x64"
            )
        );
        _output.WriteLine($"  Budget: INFORMATIONAL (see PipelineLatencyBudgets.HandoffLatencyP99Ms)");

        Assert.False(report.IsInsufficient);
        Assert.True(report.MinMs >= 0);
        Assert.True(report.MinNs <= report.P99Ns && report.P99Ns <= report.MaxNs);
    }

    // ═══ Helpers

    private static FrameContext MakeFrame(ulong seq) => new()
    {
        UpdateSequence = seq, DeltaTime = 0.016, Width = 1280, Height = 720
    };

    private static RendererManager BuildManager(EngineThreadingContext threading, RecordingDiagnosticsSink diag)
    {
        var manager  = new RendererManager(new NullLogger());
        manager.AttachThreadingContext(threading);
        manager.Attach(new StubGraphicsManager());
        manager.AttachMeshBindingFactory(_ => null!);
        manager.AttachTextureDataCapture(_ => null!);
        manager.AttachDiagnosticsSink(diag);

        return manager;
    }

    private sealed class NullLogger : LoggerBase
    {
        public override void Trace(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public override void Debug(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public override void Info(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public override void Warn(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public override void Error(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public override void Error(
            LogCategory c,
            string      ctx,
            string      m,
            Exception   e
            )
        {
        }
        public override void Fatal(
            LogCategory c,
            string      ctx,
            string      m
            )
        {
        }
        public override void Fatal(
            LogCategory c,
            string      ctx,
            string      m,
            Exception   e
            )
        {
        }
    }
}
