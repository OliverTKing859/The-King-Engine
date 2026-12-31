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
///     Throughput measurements for Game frames prepared and Render executions completed.
///     Keeps Game and Render throughput metrics separate.
/// </summary>
/// <remarks>
///     INFORMATIONAL: Timing-based assertions are not enforced due to OS scheduler variance.
/// </remarks>
[Collection("Microbenchmarks")]
public sealed class ThroughputTests
{
    private readonly ITestOutputHelper _output;
    public ThroughputTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void Measure_GameThread_FramesPerSecond()
    {
        const int Frames = 200;
        const double TargetHz = 500.0;

        var intervalCollector = new FrameLatencySampleCollector(Frames);
        using var readySignal = new ManualResetEventSlim(false);
        intervalCollector.OnFull = () => readySignal.Set();

        var diag = new RecordingDiagnosticsSink
        {
            GameTickIntervalCollector = intervalCollector,
        };

        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        var time = new TimeState(1.0 / TargetHz);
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

            Assert.True(readySignal.Wait(TimeSpan.FromSeconds(30)),
                "Game thread did not produce enough frames for throughput measurement."
            );
        }

        finally
        {
            threading.BeginShutdown();
            runtime.StopAndJoin();
        }

        var report = intervalCollector.ComputeReport(warmupCount: 50);
        Assert.False(report.IsInsufficient);

        double measuredFps = 1000.0 / report.P50Ms;
        _output.WriteLine($"[GameThread Throughput] Configured={TargetHz:F0} Hz | " +
                          $"Measured P50 interval={report.P50Ms:F3}ms → ~{measuredFps:F0} frames/s"
        );
        _output.WriteLine($"  (INFORMATIONAL: OS scheduler variance prevents exact Hz enforcement)");
        _output.WriteLine(report.Format("GameThread.TickInterval"));

        Assert.True(report.P50Ms > 0, "P50 tick interval must be positive.");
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
