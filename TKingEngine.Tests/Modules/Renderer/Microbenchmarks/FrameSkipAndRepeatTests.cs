using Xunit;

using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Threading;

using TKingEngine.Infrastructure.Logger;

using TKingEngine.Modules.Renderer.Manager;

using TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

namespace TKingEngine.Tests.Modules.Renderer.Microbenchmarks;

/// <summary>
///     Deterministic tests for RendererManager frame-skip and repeat-render tracking.
///     All tests run on a single thread that enters Game and Render roles sequentially.
///     No timing assertions.
/// </summary>
[Collection("Microbenchmarks")]
public sealed class FrameSkipAndRepeatTests : IDisposable
{
    private readonly EngineThreadingContext   _threading;
    private readonly RendererManager          _manager;
    private readonly RecordingDiagnosticsSink _diag;

    public FrameSkipAndRepeatTests()
    {
        _threading = new EngineThreadingContext();
        using (var _ = _threading.EnterRole(ThreadRole.Platform))
        {
        }
        _threading.Start();

        _diag    = new RecordingDiagnosticsSink();
        _manager = new RendererManager(new NullLogger());
        _manager.AttachThreadingContext(_threading);
        _manager.Attach(new StubGraphicsManager());
        _manager.AttachMeshBindingFactory(_ => null!);
        _manager.AttachTextureDataCapture(_ => null!);
        _manager.AttachDiagnosticsSink(_diag);
    }

    public void Dispose()
    {
        using (_threading.EnterRole(ThreadRole.Render))
            _manager.Dispose();
        _threading.Dispose();
    }

    // ═══ 1. First observed game frame

    [Fact]
    public void FirstObservedFrame_IsNotRepeat_ZeroSkips()
    {
        GamePrepare(1);
        var diag = RenderAndCapture();

        Assert.False(diag.IsRepeatedFrame);
        Assert.Equal(0, diag.SkippedGameFrames);
        Assert.Equal(1L, diag.FrameId); // first RenderFrameId
    }

    // ═══ 2. Same sequence rendered twice

    [Fact]
    public void SecondRenderSameFrame_IsRepeat_ZeroSkips()
    {
        GamePrepare(1);
        RenderAndCapture();          // first render: not a repeat
        var diag = RenderAndCapture(); // second render: same game frame

        Assert.True(diag.IsRepeatedFrame);
        Assert.Equal(0, diag.SkippedGameFrames);
    }

    [Fact]
    public void RepeatedRender_HandoffLatencyMs_IsNaN()
    {
        GamePrepare(1);
        RenderAndCapture();
        var diag = RenderAndCapture();

        Assert.True(double.IsNaN(diag.HandoffLatencyMs),
            "HandoffLatencyMs must be NaN for a repeated render."
        );
    }

    [Fact]
    public void RepeatedRender_FrameAgeMs_IncreasesMonotonically()
    {
        GamePrepare(1);
        var d1 = RenderAndCapture();
        // ═══ Small delay to ensure time advances
        System.Threading.Thread.Sleep(1);
        var d2 = RenderAndCapture();

        Assert.True(d2.FrameAgeMs >= d1.FrameAgeMs,
            $"FrameAgeMs should increase or stay same on repeat: d1={d1.FrameAgeMs:F3} d2={d2.FrameAgeMs:F3}"
        );
    }

    // ═══ 3. Consecutive sequence advancement

    [Fact]
    public void NewFrame_ConsecutiveSequence_NotRepeat_ZeroSkips()
    {
        GamePrepare(1);
        RenderAndCapture();

        GamePrepare(2);
        var diag = RenderAndCapture();

        Assert.False(diag.IsRepeatedFrame);
        Assert.Equal(0, diag.SkippedGameFrames);
    }

    [Fact]
    public void NewFrame_HandoffLatencyMs_IsNotNaN()
    {
        GamePrepare(1);
        var diag = RenderAndCapture();

        Assert.False(double.IsNaN(diag.HandoffLatencyMs),
            "HandoffLatencyMs must be a real value for a new frame."
        );
        Assert.True(diag.HandoffLatencyMs >= 0.0);
    }

    // ═══ 4. Sequence gap = 1 skip

    [Fact]
    public void SequenceGap1_ProducesOneSkip()
    {
        GamePrepare(1);
        RenderAndCapture();     // renders seq=1

        GamePrepare(3);         // seq=2 is never rendered
        var diag = RenderAndCapture();

        Assert.False(diag.IsRepeatedFrame);
        Assert.Equal(1, diag.SkippedGameFrames);
    }

    // ═══ 5. Multiple skipped frames

    [Fact]
    public void SequenceGap3_ProducesThreeSkips()
    {
        GamePrepare(1);
        RenderAndCapture();

        GamePrepare(5);         // seq=2,3,4 skipped
        var diag = RenderAndCapture();

        Assert.False(diag.IsRepeatedFrame);
        Assert.Equal(3, diag.SkippedGameFrames);
    }

    // ═══ 6. Repeat followed by new frame with skip

    [Fact]
    public void RepeatThenSkip_SkipCountRelativeToLastUniqueFrame()
    {
        GamePrepare(1);
        RenderAndCapture();     // renders seq=1 (new)
        RenderAndCapture();     // renders seq=1 (repeat)

        GamePrepare(4);         // seq=2,3 skipped since last UNIQUE render (seq=1)
        var diag = RenderAndCapture();

        Assert.False(diag.IsRepeatedFrame);
        Assert.Equal(2, diag.SkippedGameFrames);
    }

    // ═══ HELPERS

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

    private static FrameContext MakeFrame(ulong seq) => new()
    {
        UpdateSequence = seq, DeltaTime = 0.016, Width = 1280, Height = 720
    };

    private void GamePrepare(ulong seq)
    {
        using (_threading.EnterRole(ThreadRole.Game))
            _manager.PrepareFrame(MakeFrame(seq));
    }

    private RenderDiagnostics RenderAndCapture()
    {
        using (_threading.EnterRole(ThreadRole.Render))
            _manager.Render();

        return _diag.Snapshot.Render;
    }
}
