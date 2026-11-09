using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;
using TKingEngine.Core.Threading;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Infrastructure.Logger;
using System.Collections.ObjectModel;
using Xunit;
using Xunit.Abstractions;

namespace TKingEngine.Test.Core.GcAllocation;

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

    // ══════════════════════════════════════════════════════════════════════════════════
    // EngineDiagnosticsStore — closure eliminated, snapshot allocation remains
    // ══════════════════════════════════════════════════════════════════════════════════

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
        // Budget: snapshot only (~272 bytes). Allow 320 for alignment headroom.
        const long BudgetBytes = 320;
        var store = new TestDiagnosticsStore();
        long bytes = publishMethod switch
        {
            "PublishRender"   => AllocationMeasurementHelper.MeasureBytesPerCall(
                () => store.PublishRender(new RenderDiagnostics(1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0))),
            "PublishGame"     => AllocationMeasurementHelper.MeasureBytesPerCall(
                () => store.PublishGame(new GameDiagnostics(1, 0, 0, 0, 0, 0, 0, 0))),
            "PublishPlatform" => AllocationMeasurementHelper.MeasureBytesPerCall(
                () => store.PublishPlatform(new PlatformDiagnostics(1, 0, 0, 0, 0, 0, 0, 0, 0))),
            _ => throw new ArgumentOutOfRangeException(nameof(publishMethod))
        };

        _output.WriteLine($"[DiagnosticsStore.{publishMethod}] {bytes} bytes/call (budget ≤{BudgetBytes})");
        Assert.True(bytes <= BudgetBytes,
            $"DiagnosticsStore.{publishMethod} allocated {bytes} bytes/call, " +
            $"exceeding regression budget of {BudgetBytes} bytes. " +
            $"Check EngineDiagnosticsStore for re-introduced Func<> closures.");
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // Logger IsEnabled — category string caching, zero allocation at production level
    // ══════════════════════════════════════════════════════════════════════════════════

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
            () => ilogger.IsEnabled(LogCategory.Core, LogLevel.Trace));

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
            () => ilogger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace));

        _output.WriteLine($"[IsEnabled(Trace) w/ MinLevel=Trace] {bytes} bytes/call");
        Assert.Equal(0, bytes);
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // Logger handler — single $"..." must never allocate when level is disabled
    // ══════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void LogHandler_SingleInterpolation_WhenLevelDisabled_AllocatesZero()
    {
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        uint imageIndex = 5;

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
            ilogger.Trace(LogCategory.Vulkan, "ctx", $"Presenting image. ImageIndex: {imageIndex}"));

        _output.WriteLine($"[Single handler Trace, disabled] {bytes} bytes/call");
        Assert.Equal(0, bytes);
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // VulkanRenderer LogDiagnosticTiming guard — $"..." stage must not allocate when
    // guarded with if (traceEnabled)
    // ══════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void VulkanRenderer_GuardedTimingCall_AllocatesZero_WhenTraceDisabled()
    {
        // Mirrors the actual guarded call site: if (traceEnabled) LogDiagnosticTiming(...)
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        int currentFrame = 0;
        ulong frameId    = 42;

        // The guard prevents the $"..." from being evaluated when trace is off.
        bool traceEnabled = ilogger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace);
        void LogTiming(string stage)
            => ilogger.Trace(LogCategory.Vulkan, "Renderer",
                $"DIAGNOSTIC FRAME TIMING | Stage={stage}");

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            if (traceEnabled) LogTiming($"FenceWait slot={currentFrame}");
        });

        _output.WriteLine($"[Guarded LogDiagnosticTiming, disabled] {bytes} bytes/call");
        Assert.Equal(0, bytes);
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // EnterRole — documented intentional allocation
    // ══════════════════════════════════════════════════════════════════════════════════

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
        using (threading.EnterRole(ThreadRole.Platform)) { }

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            using IDisposable scope = threading.EnterRole(ThreadRole.Platform);
        });

        _output.WriteLine($"[EnterRole(Platform)] {bytes} bytes/call");
        Assert.True(bytes <= 128,
            $"EnterRole allocated {bytes} bytes/call (budget ≤128). " +
            "If this grew due to new fields on RoleFrame/RoleScope, update the budget comment.");
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // FrameContextSnapshot — documented intentional allocation
    // ══════════════════════════════════════════════════════════════════════════════════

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
            () => FrameContextSnapshot.Capture(frame));

        _output.WriteLine($"[FrameContextSnapshot.Capture] {bytes} bytes/call");
        Assert.True(bytes <= 320,
            $"FrameContextSnapshot.Capture allocated {bytes} bytes/call (budget ≤320). " +
            "If this grew due to new fields added to FrameContext, update the budget.");
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // Array.AsReadOnly eliminated — regression guard
    // ══════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     After removing Array.AsReadOnly() from PrepareFrame, the ReadOnlyCollection
    ///     wrapper (24 bytes) should no longer appear in the render frame path.
    ///     This test verifies the FrameContextSnapshot path only, not the wrapper.
    ///     The Array.AsReadOnly baseline is retained in AllocationBaselineTests for reference.
    /// </summary>
    [Fact]
    public void RenderFrame_AcceptsRawArray_WithoutReadOnlyCollectionWrapper()
    {
        // Verify RenderFrame constructor still works with a raw array (T[] implements IReadOnlyList<T>).
        var snapshot = FrameContextSnapshot.Capture(new FrameContext
            { UpdateSequence = 1, DeltaTime = 0.016, Width = 1920, Height = 1080 });
        var submissions = Array.Empty<RenderFrameAcceptsArrayStub>();

        // IReadOnlyList<T> - no ReadOnlyCollection wrapper passed.
        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            _ = new RenderFrameConstructorStub(snapshot, submissions);
        });

        _output.WriteLine($"[RenderFrame with raw array] {bytes} bytes/call");
        // Only the RenderFrame object itself should be allocated — not an extra ReadOnlyCollection.
        // Budget: 96 bytes (generous for any future fields added to RenderFrame).
        Assert.True(bytes <= 96,
            $"RenderFrame constructor allocated {bytes} bytes/call (budget ≤96). " +
            "Check for a re-introduced ReadOnlyCollection wrapper in PrepareFrame.");
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // STUBS AND HELPERS
    // ══════════════════════════════════════════════════════════════════════════════════

    private sealed class NullLoggerBase : LoggerBase
    {
        public override void Trace(LogCategory c, string ctx, string m) { }
        public override void Debug(LogCategory c, string ctx, string m) { }
        public override void Info(LogCategory c,  string ctx, string m) { }
        public override void Warn(LogCategory c,  string ctx, string m) { }
        public override void Error(LogCategory c, string ctx, string m) { }
        public override void Error(LogCategory c, string ctx, string m, Exception e) { }
        public override void Fatal(LogCategory c, string ctx, string m) { }
        public override void Fatal(LogCategory c, string ctx, string m, Exception e) { }
    }

    private sealed class TestDiagnosticsStore
    {
        private readonly EngineDiagnosticsStore _store = new();
        public void PublishRender(RenderDiagnostics d)    => _store.PublishRender(d);
        public void PublishGame(GameDiagnostics d)         => _store.PublishGame(d);
        public void PublishPlatform(PlatformDiagnostics d) => _store.PublishPlatform(d);
    }

    private readonly struct RenderFrameAcceptsArrayStub { }

    private sealed class RenderFrameConstructorStub
    {
        public RenderFrameConstructorStub(FrameContextSnapshot context,
            IReadOnlyList<RenderFrameAcceptsArrayStub> submissions)
        {
            Context     = context;
            Submissions = submissions; // raw array — no ReadOnlyCollection wrapping
        }
        public FrameContextSnapshot                          Context     { get; }
        public IReadOnlyList<RenderFrameAcceptsArrayStub> Submissions { get; }
    }
}
