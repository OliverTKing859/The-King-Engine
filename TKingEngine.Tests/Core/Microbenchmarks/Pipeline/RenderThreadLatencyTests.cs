using Xunit;
using Xunit.Abstractions;

using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Mesh.Data;

using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Threading;

using TKingEngine.Infrastructure.Logger;

using TKingEngine.Modules.Renderer.Manager;

using TKingEngine.Tests.Modules.Renderer.Microbenchmarks;

namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

/// <summary>
///     Render Thread elapsed-time measurements using real <see cref="RenderThreadRuntime"/> +
///     <see cref="RendererManager"/> + <see cref="StubGraphicsManager"/>.
/// </summary>
/// <remarks>
///     SYNTHETIC: StubGraphicsManager eliminates GPU work. Measurements reflect thread
///     scheduling, synchronization, and RendererManager logic only.
///     <br/>INFORMATIONAL: No pass/fail assertion on timing values.
/// </remarks>
[Collection("Microbenchmarks")]
public sealed class RenderThreadLatencyTests
{
    private const int TotalSamples  = 300;
    private const int WarmupSamples = 100;

    private readonly ITestOutputHelper _output;
    public RenderThreadLatencyTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void Measure_RenderThread_ExecutionDuration_Synthetic()
    {
        var execCollector     = new FrameLatencySampleCollector(TotalSamples);
        var intervalCollector = new FrameLatencySampleCollector(TotalSamples);
        var waitCollector     = new FrameLatencySampleCollector(TotalSamples);

        using var readySignal = new ManualResetEventSlim(false);
        execCollector.OnFull = () => readySignal.Set();

        var diag = new RecordingDiagnosticsSink
        {
            RenderExecDurationCollector = execCollector,
            RenderTickIntervalCollector = intervalCollector,
            RenderWaitDurationCollector = waitCollector,
        };

        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        var lifecycle = new EngineLifecycle(new NullLogger());
        lifecycle.BindThreadingContext(threading);

        var layout     = MeshVertexLayout.CreatePackedFloat32();
        var stubLogger = new NullLogger();

        var manager = new RendererManager(stubLogger);
        manager.AttachThreadingContext(threading);
        manager.Attach(new StubGraphicsManager());
        manager.AttachMeshBindingFactory(_ => null!);
        manager.AttachTextureDataCapture(_ => null!);
        manager.AttachDiagnosticsSink(diag);

        // ═══ Seed a game frame so Render has something to work on from tick 1.
        using (threading.EnterRole(ThreadRole.Game))
        {
            manager.PrepareFrame(new global::TKingEngine.Internal.Core.Frame.FrameContext
                { UpdateSequence = 1, DeltaTime = 0.016, Width = 1280, Height = 720 }
            );
        }

        lifecycle.RegisterRender(manager);

        using var renderRuntime = new RenderThreadRuntime(
            threading,
            lifecycle,
            new NullLogger(),
            diag
            );
        renderRuntime.BindPresentationHandler(_ => { });
        renderRuntime.Configure(manager.Dispose);
        renderRuntime.ConfigureRate(500.0);  // 500 Hz → 2ms ticks, 300 frames ≈ 0.6s

        try
        {
            renderRuntime.Start();
            using (threading.EnterRole(ThreadRole.Platform))
                renderRuntime.StartRuntime();

            bool completed = readySignal.Wait(TimeSpan.FromSeconds(30));
            Assert.True(completed, "Render thread did not collect enough samples within 30 seconds.");
        }

        finally
        {
            threading.BeginShutdown();
            renderRuntime.StopAndJoin();
        }

        var execReport     = execCollector.ComputeReport(WarmupSamples);
        var intervalReport = intervalCollector.ComputeReport(WarmupSamples);
        var waitReport     = waitCollector.ComputeReport(WarmupSamples);

        _output.WriteLine(execReport.Format("RenderThread.ExecutionDuration (elapsed ms) SYNTHETIC — net10.0 Release x64"));
        _output.WriteLine(intervalReport.Format("RenderThread.TickInterval (elapsed ms)"));
        _output.WriteLine(waitReport.Format("RenderThread.WaitDuration (elapsed ms)"));

        // ═══ Validity assertions (not performance thresholds).
        Assert.False(execReport.IsInsufficient, "ExecutionDuration measurement was insufficient: " + execReport.InsufficientReason);
        Assert.True(execReport.MinMs >= 0, "ExecutionDuration must be non-negative.");
        Assert.True(execReport.MinNs <= execReport.P99Ns && execReport.P99Ns <= execReport.MaxNs);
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
