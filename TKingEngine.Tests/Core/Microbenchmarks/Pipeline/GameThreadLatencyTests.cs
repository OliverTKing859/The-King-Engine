using Xunit;
using Xunit.Abstractions;

using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Threading;

using TKingEngine.Infrastructure.Logger;

using TKingEngine.Modules.Time.State;

namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

/// <summary>
///     Game Thread elapsed-time measurements using real <see cref="GameThreadRuntime"/> infrastructure.
///     Captures <see cref="TKingEngine.Internal.Core.Diagnostics.GameDiagnostics"/> via
///     <see cref="RecordingDiagnosticsSink"/>.
/// </summary>
/// <remarks>
///     INFORMATIONAL: No pass/fail assertion on latency values. Budgets in
///     <see cref="PipelineLatencyBudgets"/> are set to <c>double.MaxValue</c> until
///     baseline stability is demonstrated.
///     <br/>Run in Release configuration for authoritative measurements.
/// </remarks>
[Collection("Microbenchmarks")]
public sealed class GameThreadLatencyTests
{
    private const int TotalSamples  = 300;
    private const int WarmupSamples = 100;

    private readonly ITestOutputHelper _output;
    public GameThreadLatencyTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void Measure_GameThread_UpdateDuration_ElapsedTime()
    {
        var updateCollector  = new FrameLatencySampleCollector(TotalSamples);
        var intervalCollector = new FrameLatencySampleCollector(TotalSamples);
        var waitCollector     = new FrameLatencySampleCollector(TotalSamples);

        using var readySignal = new ManualResetEventSlim(false);
        updateCollector.OnFull = () => readySignal.Set();

        var diag = new RecordingDiagnosticsSink
        {
            GameUpdateDurationCollector = updateCollector,
            GameTickIntervalCollector   = intervalCollector,
            GameWaitDurationCollector   = waitCollector,
        };

        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        // ═══ 500 Hz, but actual OS timer resolution limits to ~64 Hz on Windows.
        var time      = new TimeState(1.0 / 500.0);
        var lifecycle = new EngineLifecycle(new NullLogger());
        lifecycle.BindThreadingContext(threading);
        var context = new EngineContext(
            new EventBus(),
            time,
            time,
            time
            );
        using var runtime = new GameThreadRuntime(
            threading,
            lifecycle,
            context,
            time,
            new NullLogger(),
            diag
            );

        runtime.Configure(
            () => { },
            _ => { },
            _ => { },
            () => { }
            );

        try
        {
            runtime.Start();
            using (threading.EnterRole(ThreadRole.Platform))
                runtime.StartRuntime(new Vec2I<int>(1280, 720));

            bool completed = readySignal.Wait(TimeSpan.FromSeconds(30));
            Assert.True(completed, "Game thread did not collect enough samples within 30 seconds.");
        }

        finally
        {
            threading.BeginShutdown();
            runtime.StopAndJoin();
        }

        var updateReport   = updateCollector.ComputeReport(WarmupSamples);
        var intervalReport = intervalCollector.ComputeReport(WarmupSamples);
        var waitReport     = waitCollector.ComputeReport(WarmupSamples);

        _output.WriteLine(updateReport.Format("GameThread.UpdateDuration (elapsed ms) — net10.0 Release x64"));
        _output.WriteLine(intervalReport.Format("GameThread.TickInterval (elapsed ms)"));
        _output.WriteLine(waitReport.Format("GameThread.WaitDuration (elapsed ms)"));

        // ═══ Informational: not enforced until baseline stability is demonstrated.
        Assert.False(updateReport.IsInsufficient, "UpdateDuration measurement was insufficient: " + updateReport.InsufficientReason);
        Assert.True(updateReport.MinMs >= 0, "UpdateDuration must be non-negative.");
        Assert.True(updateReport.MinNs <= updateReport.P50Ns && updateReport.P50Ns <= updateReport.P99Ns && updateReport.P99Ns <= updateReport.MaxNs,
            "Statistics must be ordered: Min ≤ P50 ≤ P99 ≤ Max."
        );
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
