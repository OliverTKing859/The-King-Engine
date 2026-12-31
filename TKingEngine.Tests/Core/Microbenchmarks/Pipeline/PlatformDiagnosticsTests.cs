using Xunit;
using Xunit.Abstractions;

using TKingEngine.Internal.Core.Diagnostics;

namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

/// <summary>
///     Tests that verify Platform diagnostics fields are correctly published
///     by <see cref="EngineDiagnosticsSink.PublishPlatform"/>.
/// </summary>
/// <remarks>
///     Full Platform callback resolution (every native OS callback) cannot be measured
///     from tests because Platform is driven by the native window event loop.
///     The existing diagnostic publication is throttled to at most once per ~16.7ms
///     (see EngineLoop.PublishPlatformDiagnostics). These tests verify the available
///     diagnostic fields are correct, not that every callback is captured.
/// </remarks>
[Collection("Microbenchmarks")]
public sealed class PlatformDiagnosticsTests
{
    private readonly ITestOutputHelper _output;
    public PlatformDiagnosticsTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void PublishPlatform_CorrectlyPopulatesSnapshot()
    {
        var sink = new EngineDiagnosticsSink();

        sink.PublishPlatform(
            updateCallbackSequence: 10,
            updateIntervalMs: 16.5,
            updateDurationMs: 1.2,
            renderCallbackSequence: 9,
            renderIntervalMs: 16.6,
            renderDurationMs: 2.1,
            resizeSequence: 0,
            width: 1920,
            height: 1080
            );

        PlatformDiagnostics p = sink.Snapshot.Platform;
        Assert.Equal(10, p.UpdateCallbackSequence);
        Assert.Equal(
            16.5,
            p.UpdateIntervalMs,
            precision: 6
            );
        Assert.Equal(
            1.2,
            p.UpdateDurationMs,
            precision: 6
            );
        Assert.Equal(9, p.RenderCallbackSequence);
        Assert.Equal(
            16.6,
            p.RenderIntervalMs,
            precision: 6
            );
        Assert.Equal(
            2.1,
            p.RenderDurationMs,
            precision: 6
            );
        Assert.Equal(1920u, p.Width);
        Assert.Equal(1080u, p.Height);
    }

    [Fact]
    public void PlatformDiagnostics_AvailableFields_AreDocumented()
    {
        var d = new PlatformDiagnostics(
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
        Assert.True(d.UpdateCallbackSequence >= 0);
        Assert.True(d.UpdateIntervalMs >= 0);
        Assert.True(d.UpdateDurationMs >= 0);
        Assert.True(d.RenderCallbackSequence >= 0);
        Assert.True(d.RenderIntervalMs >= 0);
        Assert.True(d.RenderDurationMs >= 0);
        Assert.True(d.Width > 0);
        Assert.True(d.Height > 0);

        _output.WriteLine("Available Platform diagnostic fields:");
        _output.WriteLine($"  UpdateCallbackSequence, UpdateIntervalMs, UpdateDurationMs");
        _output.WriteLine($"  RenderCallbackSequence, RenderIntervalMs, RenderDurationMs");
        _output.WriteLine($"  ResizeSequence, Width, Height");
        _output.WriteLine("LIMITATION: Publication is throttled to ~16.7ms intervals in production.");
        _output.WriteLine("Full per-callback resolution requires a native window; not available in tests.");
    }
}
