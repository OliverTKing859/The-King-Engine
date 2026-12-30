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
///     Stage 2 baseline measurements.
///     Each test measures bytes allocated per call for a specific confirmed allocation candidate.
///     Results are written to xUnit output for reference. No pass/fail threshold is applied
///     at this stage — these tests produce the baselines used to set thresholds later.
/// </summary>
[Collection("GcAllocation")]
public sealed class AllocationBaselineTests
{
    private readonly ITestOutputHelper _output;

    public AllocationBaselineTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // DIAGNOSTICS STORE PUBLISH BASELINES
    // ══════════════════════════════════════════════════════════════════════════════════
    // ═══ Confirmed-01.

    [Fact]
    public void Measure_DiagnosticsStore_PublishRender()
    {
        var store = new EngineDiagnosticsStore_Accessor();
        var diag  = new RenderDiagnostics(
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
            1920,
            1080,
            0,
            0,
            0
            );

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => store.PublishRender(diag)
            );

        Report("[DiagnosticsStore.PublishRender]", bytes);
    }

    [Fact]
    public void Measure_DiagnosticsStore_PublishGame()
    {
        var store = new EngineDiagnosticsStore_Accessor();
        var diag  = new GameDiagnostics(
            1,
            0.016,
            1.0,
            1,
            0.5,
            0,
            16.6,
            14.0
            );

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => store.PublishGame(diag)
            );

        Report("[DiagnosticsStore.PublishGame]", bytes);
    }

    [Fact]
    public void Measure_DiagnosticsStore_PublishPlatform()
    {
        var store = new EngineDiagnosticsStore_Accessor();
        var diag  = new PlatformDiagnostics(
            1,
            16.0,
            1.0,
            1,
            16.0,
            3.0,
            0,
            1920,
            1080
            );

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => store.PublishPlatform(diag)
            );

        Report("[DiagnosticsStore.PublishPlatform]", bytes);
    }

    [Fact]
    public void Measure_DiagnosticsStore_PublishRenderSchedule_ViaSink()
    {
        var sink = new EngineDiagnosticsSink();
        // ═══ Prime with an initial render snapshot so PublishRenderSchedule has a
        // ═══ previous value to merge into.
        sink.PublishRender(
            1,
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

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => sink.PublishRenderSchedule(
                1,
                16.0,
                14.0,
                2.0
                )
            );

        Report("[DiagnosticsSink.PublishRenderSchedule]", bytes);
    }

    // ═══ EngineThreadingContext. EnterRole — Confirmed-10.

    [Fact]
    public void Measure_EnterRole_Platform()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();

        // ═══ Prime: ensure the thread is the Platform owner.
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            using IDisposable scope = threading.EnterRole(ThreadRole.Platform);
        }
        );

        Report("[EnterRole(Platform)] (RoleFrame + RoleScope)", bytes);
    }

    // ═══ FrameContextSnapshot. Capture — Confirmed-03.

    [Fact]
    public void Measure_FrameContextSnapshot_Capture()
    {
        var frame = new FrameContext
        {
            UpdateSequence = 1, DeltaTime = 0.016, Alpha = 0.5,
            Width = 1920, Height = 1080
        };

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => FrameContextSnapshot.Capture(frame)
            );

        Report("[FrameContextSnapshot.Capture]", bytes);
    }

    // ═══ new FrameContext — Confirmed-04.

    [Fact]
    public void Measure_FrameContext_New()
    {
        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            var _ = new FrameContext
            {
                UpdateSequence = 1, DeltaTime = 0.016, Alpha = 0.5,
                Width = 1920, Height = 1080
            };
        }
        );

        Report("[new FrameContext()]", bytes);
    }

    // ═══ new RenderFrame — Confirmed-05.

    [Fact]
    public void Measure_RenderFrame_New()
    {
        // ═══ Raw T[] is passed directly; T[] implements IReadOnlyList<T> so no wrapper is needed.
        var snapshot = FrameContextSnapshot.Capture(new FrameContext
            { UpdateSequence = 1, DeltaTime = 0.016, Width = 1920, Height = 1080 }
        );
        var submissions = Array.Empty<RenderSubmission>();

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            _ = new RenderFrame(snapshot, submissions);
        }
        );

        Report("[new RenderFrame()]", bytes);
    }

    // ═══ Array.AsReadOnly() wrapper — Confirmed-11.

    [Fact]
    public void Measure_ArrayAsReadOnly_Wrapper()
    {
        var array = new int[] { 1, 2, 3 };

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => Array.AsReadOnly(array)
            );

        Report("[Array.AsReadOnly(array)] (ReadOnlyCollection<T> wrapper)", bytes);
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // LOGGER ENABLE CHECK BASELINES
    // ══════════════════════════════════════════════════════════════════════════════════
    // ═══ Via LoggerBase (ToCategoryString path) — C-10/C-12.

    [Fact]
    public void Measure_LoggerBase_IsEnabled_Trace_WhenMinLevelIsInfo()
    {
        // ═══ LoggerBase. IsEnabled with MinimumLevel=Info and a Trace query:
        // ═══ early exit before ToCategoryString → should be 0 bytes.
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => ilogger.IsEnabled(LogCategory.Core, LogLevel.Trace)
            );

        Report("[LoggerBase.IsEnabled(Trace) with MinLevel=Info]", bytes);
    }

    [Fact]
    public void Measure_LoggerBase_IsEnabled_Trace_WhenMinLevelIsTrace()
    {
        // ═══ LoggerBase. IsEnabled with MinimumLevel=Trace and a Trace query:
        // ═══ proceeds to IsBlocked → calls ToCategoryString → allocates.
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Trace };
        ILogger ilogger = logger;

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(
            () => ilogger.IsEnabled(LogCategory.Vulkan, LogLevel.Trace)
            );

        Report("[LoggerBase.IsEnabled(Trace) with MinLevel=Trace]", bytes);
    }

    // ══════════════════════════════════════════════════════════════════════════════════
    // LOGGER STRING BUILDING BASELINES
    // ══════════════════════════════════════════════════════════════════════════════════
    // ═══ Confirmed-12.

    [Fact]
    public void Measure_MultiPartInterpolation_Bypass_WhenTraceDisabled()
    {
        // ═══ Demonstrates the $"..." + $"..." + $"..." concatenation pattern.
        // ═══ Concatenation produces a plain string before the method call, so the
        // ═══ interpolated-string-handler overload is never selected. In production
        // ═══ code with a real (non-trivial) logger, strings are always built before
        // ═══ the call regardless of log level.
        // ═══ NOTE: This test uses NullLoggerBase (empty Trace method). In Release,
        // ═══ the JIT devirtualizes and inlines the no-op, eliminating string-building
        // ═══ as dead code, so the measured allocation may be 0. The pattern remains
        // ═══ architecturally problematic in production where the logger cannot be
        // ═══ inlined away. See AllocationRegressionGuardTests for the guarded fix.
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        long timestamp = System.Diagnostics.Stopwatch.GetTimestamp();
        ulong frameId  = 42;
        int   slot     = 0;
        uint  image    = 0;

        // ═══ Exactly mirrors the pattern at VulkanRenderer.cs:309–311.
        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            ilogger.Trace(LogCategory.Vulkan, "Renderer",
                $"DIAGNOSTIC ACQUIRE | Timestamp={timestamp} | FrameId={frameId} | Slot={slot} | " +
                $"ImageIndex={image} | Result=Success | " +
                $"Thread={System.Threading.Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={System.Environment.CurrentManagedThreadId}"
            );
        }
        );

        Report("[3-part concat Trace when MinLevel=Info]", bytes);
    }

    [Fact]
    public void Measure_SingleInterpolation_Handler_WhenTraceDisabled()
    {
        // ═══ Simulates single $"..." that DOES use the handler.
        // ═══ Should be near 0 bytes when Trace is disabled.
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        uint imageIndex = 5;

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            ilogger.Trace(LogCategory.Vulkan, "Renderer",
                $"STEP 9 | Presenting image. ImageIndex: {imageIndex}"
            );
        }
        );

        Report("[single $\"...\" Trace when MinLevel=Info]", bytes);
    }

    [Fact]
    public void Measure_LogDiagnosticTiming_StageStringParameter_WhenTraceDisabled()
    {
        // ═══ Simulates calling LogDiagnosticTiming with a $"..." stage arg.
        // ═══ The $"..." is a STRING parameter → materializes before the call.
        var logger = new NullLoggerBase { MinimumLevel = LogLevel.Info };
        ILogger ilogger = logger;
        int currentFrame = 0;

        // ═══ Helper mimicking LogDiagnosticTiming signature.
        void LogTiming(string stage) =>
            ilogger.Trace(LogCategory.Vulkan, "Renderer",
                $"DIAGNOSTIC FRAME TIMING | Stage={stage}"
            );

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            // ═══ $"..." stage arg: materializes before LogTiming is called.
            LogTiming($"FenceWait slot={currentFrame}");
        }
        );

        Report("[LogDiagnosticTiming with $\"...\" stage when MinLevel=Info]", bytes);
    }

    // ═══ OverlayFrameSnapshot — Confirmed-02 (residual allocations).

    [Fact]
    public void Measure_ImGuiLike_ToArray_Triple_CurrentState()
    {
        // ═══ Measures the three .ToArray() calls in ImGuiService.ExtractFrameSnapshot().
        // ═══ Uses realistic list sizes (typical debug overlay).
        var vertices = new System.Collections.Generic.List<int>(capacity: 512);
        var indices  = new System.Collections.Generic.List<ushort>(capacity: 512);
        var commands = new System.Collections.Generic.List<int>(capacity: 16);

        for (int i = 0; i < 200; i++)
            vertices.Add(i);
        for (int i = 0; i < 300; i++)
            indices.Add((ushort)i);
        for (int i = 0; i < 8;   i++)
            commands.Add(i);

        long bytes = AllocationMeasurementHelper.MeasureBytesPerCall(() =>
        {
            var _ = vertices.ToArray();
            var __ = indices.ToArray();
            var ___ = commands.ToArray();
        }
        );

        Report("[ImGui-like 3×ToArray (200v/300i/8c)]", bytes);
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

    // ═══ Internal accessor for EngineDiagnosticsStore (internal type).
    private sealed class EngineDiagnosticsStore_Accessor
    {
        private readonly EngineDiagnosticsStore _store = new();

        public void PublishRender(RenderDiagnostics d)   => _store.PublishRender(d);
        public void PublishGame(GameDiagnostics d)        => _store.PublishGame(d);
        public void PublishPlatform(PlatformDiagnostics d) => _store.PublishPlatform(d);
    }

    private void Report(string label, long bytes)
        => _output.WriteLine($"{label}: {bytes} bytes/call");
}
