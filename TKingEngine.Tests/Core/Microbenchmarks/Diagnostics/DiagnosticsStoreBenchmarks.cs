using Xunit;
using Xunit.Abstractions;

using TKingEngine.Internal.Core.Diagnostics;

namespace TKingEngine.Tests.Core.Microbenchmarks.Diagnostics;

/// <summary>
///     CPU microbenchmarks for <see cref="EngineDiagnosticsStore"/> and
///     <see cref="EngineDiagnosticsSink"/> publish operations.
///
///     These tests report timing and allocation. No pass/fail threshold is applied.
///     Run in Release configuration for authoritative measurements.
/// </summary>
[Collection("Microbenchmarks")]
public sealed class DiagnosticsStoreBenchmarks
{
    private readonly ITestOutputHelper _output;

    public DiagnosticsStoreBenchmarks(ITestOutputHelper output) => _output = output;

    // ════════════════════════════════════════════════════════════════════════════════
    // DIAGNOSTICS STORE PUBLISH BENCHMARKS
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Isolated store (no Sink overhead).

    [Fact]
    public void Bench_DiagnosticsStore_PublishRender()
    {
        var store = new EngineDiagnosticsStore();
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

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => store.PublishRender(diag)
            );

        Report("[DiagnosticsStore.PublishRender]", profile);
    }

    [Fact]
    public void Bench_DiagnosticsStore_PublishGame()
    {
        var store = new EngineDiagnosticsStore();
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

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => store.PublishGame(diag)
            );

        Report("[DiagnosticsStore.PublishGame]", profile);
    }

    [Fact]
    public void Bench_DiagnosticsStore_PublishPlatform()
    {
        var store = new EngineDiagnosticsStore();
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

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => store.PublishPlatform(diag)
            );

        Report("[DiagnosticsStore.PublishPlatform]", profile);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // DIAGNOSTICS SINK PUBLISH BENCHMARKS
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Covers the PublishRenderSchedule merge path.

    [Fact]
    public void Bench_DiagnosticsSink_PublishRender()
    {
        var sink = new EngineDiagnosticsSink();

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => sink.PublishRender(
                1,
                0,
                16.0,
                0,
                0,
                1920,
                1080,
                false,
                0,
                double.NaN
                )
            );

        Report("[DiagnosticsSink.PublishRender]", profile);
    }

    [Fact]
    public void Bench_DiagnosticsSink_PublishGame()
    {
        var sink = new EngineDiagnosticsSink();

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => sink.PublishGame(
                1,
                0.016,
                1.0,
                1,
                0.5,
                0,
                16.6,
                14.0
                )
            );

        Report("[DiagnosticsSink.PublishGame]", profile);
    }

    [Fact]
    public void Bench_DiagnosticsSink_PublishPlatform()
    {
        var sink = new EngineDiagnosticsSink();

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => sink.PublishPlatform(
                1,
                16.0,
                1.0,
                1,
                16.0,
                3.0,
                0,
                1920,
                1080
                )
            );

        Report("[DiagnosticsSink.PublishPlatform]", profile);
    }

    [Fact]
    public void Bench_DiagnosticsSink_PublishRenderSchedule()
    {
        // ═══ Prime the sink so PublishRenderSchedule has an existing snapshot to merge.
        var sink = new EngineDiagnosticsSink();
        sink.PublishRender(
            1,
            0,
            16.0,
            0,
            0,
            1920,
            1080,
            false,
            0,
            double.NaN
            );

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => sink.PublishRenderSchedule(
                1,
                16.6,
                14.0,
                2.0
                )
            );

        Report("[DiagnosticsSink.PublishRenderSchedule]", profile);
    }

    // ═══ Snapshot read — consumer path.

    [Fact]
    public void Bench_DiagnosticsSink_SnapshotRead()
    {
        // ═══ Measures the Volatile. Read path consumed by the UI / overlay.
        var sink = new EngineDiagnosticsSink();
        sink.PublishRender(
            1,
            0,
            16.0,
            0,
            0,
            1920,
            1080,
            false,
            0,
            double.NaN
            );

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => {
                      var _ = sink.Snapshot; }
            );

        Report("[DiagnosticsSink.Snapshot (Volatile.Read)]", profile);
    }

    private void Report(string label, MicrobenchmarkHelper.ExecutionProfile profile)
        => _output.WriteLine($"{label}: {profile}");
}
