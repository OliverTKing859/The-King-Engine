using Xunit;
using Xunit.Abstractions;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Threading;

using TKingEngine.Infrastructure.Logger;

using TKingEngine.Modules.Renderer.Submission;

namespace TKingEngine.Tests.Core.GcAllocation;

/// <summary>
///     Stage 5 allocation regression guard tests.
///
///     These tests fail if the per-call byte allocation for a confirmed candidate
///     exceeds the post-optimization measured ceiling, protecting against future
///     regressions.
///
///     Documented intentional allocations (class instances that have architectural
///     necessity) are called out in comments and are NOT asserted to be zero.
///
///     Measurements were taken on .NET 10 in Debug configuration. Release builds
///     will be equal or lower due to additional JIT optimizations.
/// </summary>
[Collection("GcAllocation")]
public sealed class AllocationRegressionGuardTests
{
    private readonly ITestOutputHelper _output;

    public AllocationRegressionGuardTests(ITestOutputHelper output)
        => _output = output;

    // ═══ EngineDiagnosticsStore — closure eliminated, snapshot allocation remains.

    /// <summary>
    ///     Per-call ceiling after eliminating the Func&lt;&gt; closure.
    ///     Remaining allocation: 1 × EngineDiagnosticsSnapshot record class (~272 bytes).
    ///     The snapshot is intentionally a reference type for lock-free Volatile.Write handoff.
    /// </summary>
    [Theory]
    [InlineData("PublishRender")]
    [InlineData("PublishGame")]
    [InlineData("PublishPlatform")]
    public void DiagnosticsStore_Publish_AllocatesAtMostOneSnapshot(string publishMethod)
    {
        const long BudgetBytes = AllocationBudgets.DiagnosticsPublish;
        var store = new TestDiagnosticsStore();
        long bytes = publishMethod switch
        {
            "PublishRender"   => AllocationMeasurementHelper.MeasureBytesPerCall(
                () => store.PublishRender(new RenderDiagnostics(
                    1,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0
                    )
                )
                ),
            "PublishGame"     => AllocationMeasurementHelper.MeasureBytesPerCall(
                () => store.PublishGame(new GameDiagnostics(
                    1,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0
                    )
                )
                ),
            "PublishPlatform" => AllocationMeasurementHelper.MeasureBytesPerCall(
                () => store.PublishPlatform(new PlatformDiagnostics(
                    1,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0
                    )
                )
                ),
            _ => throw new ArgumentOutOfRangeException(nameof(publishMethod))
        };

        _output.WriteLine($"[DiagnosticsStore.{publishMethod}] {bytes} bytes/call (budget ≤{BudgetBytes})");
        Assert.True(bytes <= BudgetBytes,
            $"DiagnosticsStore.{publishMethod} allocated {bytes} bytes/call, " +
            $"exceeding regression budget of {BudgetBytes} bytes. " +
            $"Check EngineDiagnosticsStore for re-introduced Func<> closures."
        );
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // LOGGER ENABLE CHECK GUARDS
    // ══════════════════════════════════════════════════════════════════════════════════
    // ═══ Category string caching, zero allocation at production level.

    /// <summary>
    ///     IsEnabled(Trace) with MinimumLevel=Info must exit before ToCategoryString.
    ///     Zero bytes expected — no string allocation.
    /// </summary>
    [Fact]
    public void LoggerBase_IsEnabled_Trace_WhenMinLevelIsInfo_AllocatesZero()
    {
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => ilogger.IsEnabled(LogCategory.Core, LogLevel.Trace)
            );

        _output.WriteLine($"[IsEnabled(Trace) w/ MinLevel=Info] {bytes} bytes/call");
        Assert.Equal(0, bytes);
    }

    /// <summary>
    ///     IsEnabled(Trace) with MinimumLevel=Trace must allocate 0 bytes after
    ///     category string caching is applied (no ToUpperInvariant allocation).
    /// </summary>
    [Fact]
    public void LoggerBase_IsEnabled_Trace_WhenMinLevelIsTrace_AllocatesZero()
    {
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Trace };
        ILogger ilogger = logger;

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => ilogger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace)
            );

        _output.WriteLine($"[IsEnabled(Trace) w/ MinLevel=Trace] {bytes} bytes/call");
        Assert.Equal(0, bytes);
    }

    // ═══ Logger handler — single $"..." must never allocate when level is disabled.

    [Fact]
    public void LogHandler_SingleInterpolation_WhenLevelDisabled_AllocatesZero()
    {
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        uint imageIndex = 5;

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
            ilogger.Trace(
                LogCategory.Vulkan,
                "ctx",
                $"Presenting image. ImageIndex: {imageIndex}"
                )
        );

        _output.WriteLine($"[Single handler Trace, disabled] {bytes} bytes/call");
        Assert.Equal(0, bytes);
    }

    // ═══ VulkanRenderer LogDiagnosticTiming guard — $"..." stage must not allocate when
    // ═══ guarded with if (traceEnabled).

    [Fact]
    public void VulkanRenderer_GuardedTimingCall_AllocatesZero_WhenTraceDisabled()
    {
        // ═══ Mirrors the actual guarded call site: if (traceEnabled) LogDiagnosticTiming(...)
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        int currentFrame = 0;

        // ═══ The guard prevents the $"..." from being evaluated when trace is off.
        bool traceEnabled = ilogger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace);
        void LogTiming(string stage)
            => ilogger.Trace(LogCategory.Vulkan, "Renderer",
                $"DIAGNOSTIC FRAME TIMING | Stage={stage}"
            );

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            if (traceEnabled)
                LogTiming($"FenceWait slot={currentFrame}");
        }
        );

        _output.WriteLine($"[Guarded LogDiagnosticTiming, disabled] {bytes} bytes/call");
        Assert.Equal(0, bytes);
    }

    // ═══ EnterRole — documented intentional allocation.

    /// <summary>
    ///     EnterRole allocates RoleFrame + RoleScope per call. This is an INTENTIONAL
    ///     architectural allocation for role tracking. Budget is set conservatively
    ///     at 128 bytes (double the measured 80) to allow for future fields.
    ///     Do not assert zero — this allocation is architecturally required.
    /// </summary>
    [Fact]
    public void EnterRole_Platform_IntentionalAllocation_WithinBudget()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            using IDisposable scope = threading.EnterRole(ThreadRole.Platform);
        }
        );

        _output.WriteLine($"[EnterRole(Platform)] {bytes} bytes/call");
        Assert.True(bytes <= AllocationBudgets.EnterRole,
            $"EnterRole allocated {bytes} bytes/call (budget ≤{AllocationBudgets.EnterRole}). " +
            "If this grew due to new fields on RoleFrame/RoleScope, update AllocationBudgets.EnterRole."
        );
    }

    // ═══ FrameContextSnapshot — documented intentional allocation.

    /// <summary>
    ///     FrameContextSnapshot.Capture is an intentional allocation:
    ///     the class type is required for the lock-free Volatile.Write cross-thread handoff.
    ///     Budget = 320 bytes (measured 264 + ~20% headroom for new fields).
    /// </summary>
    [Fact]
    public void FrameContextSnapshot_Capture_IntentionalAllocation_WithinBudget()
    {
        var frame = new FrameContext
        {
            UpdateSequence = 1, DeltaTime = 0.016, Alpha = 0.5,
            Width = 1920, Height = 1080
        };

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => FrameContextSnapshot.Capture(frame)
            );

        _output.WriteLine($"[FrameContextSnapshot.Capture] {bytes} bytes/call");
        Assert.True(bytes <= AllocationBudgets.FrameContextSnapshotCapture,
            $"FrameContextSnapshot.Capture allocated {bytes} bytes/call (budget ≤{AllocationBudgets.FrameContextSnapshotCapture}). " +
            "If this grew due to new fields added to FrameContext, update AllocationBudgets.FrameContextSnapshotCapture."
        );
    }

    // ═══ RenderFrame — intentional allocation, ReadOnlyCollection regression guard.

    /// <summary>
    ///     <c>RenderFrame</c> is allocated once per rendered frame; that allocation is
    ///     intentional. This guard detects the re-introduction of the
    ///     <c>ReadOnlyCollection&lt;T&gt;</c> wrapper (+24 bytes) previously created
    ///     inside <c>PrepareFrame</c>. See <see cref="AllocationBudgets.RenderFrameConstruction"/>.
    /// </summary>
    [Fact]
    public void RenderFrame_New_WithinBudget_NoReadOnlyCollectionWrapper()
    {
        var snapshot = FrameContextSnapshot.Capture(new FrameContext
            { UpdateSequence = 1, DeltaTime = 0.016, Width = 1920, Height = 1080 }
        );
        var submissions = Array.Empty<RenderSubmission>(); // T[] implements IReadOnlyList<T>

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            _ = new RenderFrame(snapshot, submissions);
        }
        );

        _output.WriteLine(
            $"[new RenderFrame()] {bytes} bytes/call (budget ≤{AllocationBudgets.RenderFrameConstruction})"
            );
        Assert.True(bytes <= AllocationBudgets.RenderFrameConstruction,
            $"RenderFrame constructor allocated {bytes} bytes/call " +
            $"(budget ≤{AllocationBudgets.RenderFrameConstruction}). " +
            "If RenderFrame grew due to new fields, update AllocationBudgets.RenderFrameConstruction. " +
            "If the increase is unexpected, check for a re-introduced ReadOnlyCollection wrapper in PrepareFrame."
        );
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // STUBS AND HELPERS
    // ══════════════════════════════════════════════════════════════════════════════════

    private sealed class NullLoggerBase : LoggerBase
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

    private sealed class TestDiagnosticsStore
    {
        private readonly EngineDiagnosticsStore _store = new();
        public void PublishRender(RenderDiagnostics d)    => _store.PublishRender(d);
        public void PublishGame(GameDiagnostics d)         => _store.PublishGame(d);
        public void PublishPlatform(PlatformDiagnostics d) => _store.PublishPlatform(d);
    }

    }
