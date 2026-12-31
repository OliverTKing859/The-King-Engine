using Xunit;
using Xunit.Abstractions;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Infrastructure.Logger;

namespace TKingEngine.Tests.Core.Microbenchmarks.Diagnostics;

/// <summary>
///     CPU microbenchmarks for <see cref="LoggerBase.IsEnabled"/> and the interpolated
///     string handler dispatch paths.
///
///     Covers both the disabled (early-exit) and enabled (full dispatch) paths to
///     characterize the cost difference between guarded and unguarded log calls.
/// </summary>
[Collection("Microbenchmarks")]
public sealed class LoggerBenchmarks
{
    private readonly ITestOutputHelper _output;

    public LoggerBenchmarks(ITestOutputHelper output) => _output = output;

    // ════════════════════════════════════════════════════════════════════════════════
    // LOGGER ISENABLED LEVEL FILTER BENCHMARKS
    // ════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_IsEnabled_Trace_WhenMinLevelIsInfo()
    {
        // ═══ Fast path: level < MinimumLevel → early return before ToCategoryString.
        var logger  = new NullLogger { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => ilogger.IsEnabled(LogCategory.Core, LogLevel.Trace)
            );

        Report("[IsEnabled(Trace) MinLevel=Info — early exit]", profile);
    }

    [Fact]
    public void Bench_IsEnabled_Trace_WhenMinLevelIsTrace()
    {
        // ═══ Full path: proceeds to IsBlocked → ToCategoryString (cached FrozenDictionary lookup).
        var logger  = new NullLogger { MinimumLevel = LogLevel.Trace };
        ILogger ilogger = logger;

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => ilogger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace)
            );

        Report("[IsEnabled(Trace) MinLevel=Trace — full path]", profile);
    }

    [Fact]
    public void Bench_IsEnabled_Info_WhenMinLevelIsInfo()
    {
        // ═══ Production path: Info level with MinLevel=Info, no category suppression.
        var logger  = new NullLogger { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => ilogger.IsEnabled(LogCategory.Core, LogLevel.Info)
            );

        Report("[IsEnabled(Info) MinLevel=Info — full path]", profile);
    }

    // ═══ Single-interpolation handler — disabled path (zero allocation expected).

    [Fact]
    public void Bench_TraceHandler_SingleInterpolation_Disabled()
    {
        var logger  = new NullLogger { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        uint imageIndex = 42;

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
            ilogger.Trace(LogCategory.Vulkan, "Renderer",
                $"Presenting image. ImageIndex: {imageIndex}"
            )
        );

        Report("[Trace $\"...\" handler, Trace disabled]", profile);
    }

    // ═══ Single-interpolation handler — enabled path (full string build)
    // ═══ Using SinkLogger to prevent dead-code elimination of the string in Release.

    [Fact]
    public void Bench_TraceHandler_SingleInterpolation_Enabled()
    {
        // ═══ SinkLogger stores the last message so the JIT cannot eliminate string building.
        var logger  = new SinkLogger { MinimumLevel = LogLevel.Trace };
        ILogger ilogger = logger;
        uint imageIndex = 42;

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
            ilogger.Trace(LogCategory.Vulkan, "Renderer",
                $"Presenting image. ImageIndex: {imageIndex}"
            )
        );

        Report("[Trace $\"...\" handler, Trace enabled — full string build]", profile);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DIRECT STRING TRACE BENCHMARKS
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Bypasses handler, string already built by caller.

    [Fact]
    public void Bench_Trace_DirectStringCall_Enabled()
    {
        var logger  = new SinkLogger { MinimumLevel = LogLevel.Trace };
        ILogger ilogger = logger;
        const string Message = "Engine loop tick.";

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
            ilogger.Trace(
                LogCategory.Core,
                "EngineLoop",
                Message
                )
        );

        Report("[Trace(string) direct call, enabled]", profile);
    }

    [Fact]
    public void Bench_Trace_DirectStringCall_Disabled()
    {
        var logger  = new NullLogger { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        const string Message = "Engine loop tick.";

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
            ilogger.Trace(
                LogCategory.Core,
                "EngineLoop",
                Message
                )
        );

        Report("[Trace(string) direct call, disabled]", profile);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════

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

    /// <summary>
    ///     Logger that stores the last message to prevent the JIT from eliminating
    ///     string building as dead code on the enabled execution path.
    /// </summary>
    private sealed class SinkLogger : LoggerBase
    {
        // ═══ Volatile write prevents the assignment from being optimised away.
        private string? _last;

        public override void Trace(
            LogCategory c,
            string      ctx,
            string      m
            ) => _last = m;
        public override void Debug(
            LogCategory c,
            string      ctx,
            string      m
            ) => _last = m;
        public override void Info(
            LogCategory c,
            string      ctx,
            string      m
            ) => _last = m;
        public override void Warn(
            LogCategory c,
            string      ctx,
            string      m
            ) => _last = m;
        public override void Error(
            LogCategory c,
            string      ctx,
            string      m
            ) => _last = m;
        public override void Error(
            LogCategory c,
            string      ctx,
            string      m,
            Exception   e
            ) => _last = m;
        public override void Fatal(
            LogCategory c,
            string      ctx,
            string      m
            ) => _last = m;
        public override void Fatal(
            LogCategory c,
            string      ctx,
            string      m,
            Exception   e
            ) => _last = m;
    }

    private void Report(string label, MicrobenchmarkHelper.ExecutionProfile profile)
        => _output.WriteLine($"{label}: {profile}");
}
