using TKingEngine.Internal.Core.Frame;
using Xunit;
using Xunit.Abstractions;

namespace TKingEngine.Tests.Core.Microbenchmarks.FrameContext;

/// <summary>
///     CPU microbenchmarks for <see cref="TKingEngine.Internal.Core.Frame.FrameContext"/>
///     and <see cref="FrameContextSnapshot"/> construction and capture operations.
///
///     These are hot-path operations that run every game and render frame.
/// </summary>
[Collection("Microbenchmarks")]
public sealed class FrameContextBenchmarks
{
    private readonly ITestOutputHelper _output;

    public FrameContextBenchmarks(ITestOutputHelper output) => _output = output;

    private void Report(string label, MicrobenchmarkHelper.ExecutionProfile profile)
        => _output.WriteLine($"{label}: {profile}");

    // ══════════════════════════════════════════════════════════════════════════════
    // FrameContext construction — happens every game tick
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_FrameContext_New()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            _ = new TKingEngine.Internal.Core.Frame.FrameContext
            {
                UpdateSequence = 1,
                DeltaTime      = 0.016,
                Alpha          = 0.5,
                Width          = 1920,
                Height         = 1080
            };
        });

        Report("[new FrameContext { ... }]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // FrameContextSnapshot.Capture — Game-to-Render handoff every game tick
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_FrameContextSnapshot_Capture_Minimal()
    {
        var frame = new TKingEngine.Internal.Core.Frame.FrameContext
        {
            UpdateSequence = 1,
            DeltaTime      = 0.016,
            Alpha          = 0.0,
            Width          = 1920,
            Height         = 1080
        };

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => FrameContextSnapshot.Capture(frame));

        Report("[FrameContextSnapshot.Capture — minimal (no matrix data)]", profile);
    }

    [Fact]
    public void Bench_FrameContextSnapshot_Capture_WithMatrices()
    {
        // Represents a typical in-flight frame with view/projection matrices set.
        var frame = new TKingEngine.Internal.Core.Frame.FrameContext
        {
            UpdateSequence = 42,
            DeltaTime      = 0.01667,
            Alpha          = 0.5,
            Width          = 1920,
            Height         = 1080,
            DiagnosticUpdateSequence = 42,
            DiagnosticInputSequence  = 7,
            DiagnosticResizeSequence = 0
        };

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => FrameContextSnapshot.Capture(frame));

        Report("[FrameContextSnapshot.Capture — with diagnostic fields]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // FrameContextSnapshot.CreateRenderContext — Render-thread frame context
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_FrameContextSnapshot_CreateRenderContext()
    {
        var frame = new TKingEngine.Internal.Core.Frame.FrameContext
        {
            UpdateSequence = 1,
            DeltaTime      = 0.016,
            Alpha          = 0.5,
            Width          = 1920,
            Height         = 1080
        };
        var snapshot = FrameContextSnapshot.Capture(frame);

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => snapshot.CreateRenderContext());

        Report("[FrameContextSnapshot.CreateRenderContext]", profile);
    }
}
