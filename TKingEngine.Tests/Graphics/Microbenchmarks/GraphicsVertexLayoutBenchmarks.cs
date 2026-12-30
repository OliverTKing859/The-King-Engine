using Xunit;
using Xunit.Abstractions;

using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Neutral.Graphics.Pipeline;

using TKingEngine.Tests.Core.Microbenchmarks;

namespace TKingEngine.Tests.Graphics.Microbenchmarks;

/// <summary>
///     CPU microbenchmarks for <see cref="GraphicsVertexLayout"/> construction,
///     hashing, equality, and pipeline-cache-lookup cost.
///
///     All Release baselines use
///     <c>dotnet test -c Release --filter "FullyQualifiedName~GraphicsVertexLayoutBenchmarks"</c>
///     against <c>net10.0 / .NET 10.0.15 / x64</c>.
/// </summary>
/// <remarks>
///     Performance wall (BEFORE hash caching — 2026-11-19 baseline):
///     <list type="bullet">
///       <item>GetHashCode — 2-element layout: 68 ns/call | 0 bytes/call</item>
///       <item>GetHashCode — 4-element layout: 113 ns/call | 0 bytes/call</item>
///       <item>Equals — equal 2-element layouts: 84 ns/call | 0 bytes/call</item>
///       <item>Construction — 2-element layout: 86 ns/call | 200 bytes/call</item>
///       <item>Dict lookup (hit) — 2-element key: 164 ns/call | 0 bytes/call</item>
///     </list>
///     Performance wall (AFTER hash caching — 2026-11-19):
///     <list type="bullet">
///       <item>GetHashCode — 2-element layout: 3 ns/call | 0 bytes/call  (↓ 96 %)</item>
///       <item>GetHashCode — 4-element layout: 3 ns/call | 0 bytes/call  (↓ 97 %)</item>
///       <item>Equals — equal 2-element layouts: 83 ns/call | 0 bytes/call (unchanged)</item>
///       <item>Construction — 2-element layout: 132 ns/call | 200 bytes/call (↑ one-time cost: hash pre-computed + stride validated)</item>
///       <item>Dict lookup (hit) — 2-element key: 104 ns/call | 0 bytes/call (↓ 37 %)</item>
///     </list>
///     All baselines measured 2026-11-19 on net10.0 / .NET 10.0.15 / Release x64 / Windows.
/// </remarks>
[Collection("Microbenchmarks")]
public sealed class GraphicsVertexLayoutBenchmarks
{
    private readonly ITestOutputHelper _output;

    // ═══ Pre-built layouts reused across benchmark iterations to isolate the
    // ═══ operation under test from construction overhead.
    private readonly GraphicsVertexLayout _layout2;
    private readonly GraphicsVertexLayout _layout2b;
    private readonly GraphicsVertexLayout _layout4;

    // ═══ Pre-built dict simulating the pipeline cache keyed by layout.
    private readonly Dictionary<GraphicsVertexLayout, int> _cache2;

    public GraphicsVertexLayoutBenchmarks(ITestOutputHelper output)
    {
        _output = output;

        _layout2 = new GraphicsVertexLayout(
        [
            new MeshVertexElement(
                "POSITION",
                2,
                MeshVertexElementFormat.Float32,
                0,
                0
                ),
            new MeshVertexElement(
                "UV",
                2,
                MeshVertexElementFormat.Float32,
                8,
                1
                ),
        ], 16
        );

        // ═══ Equal to _layout2 by value — a distinct instance with the same elements and stride.
        _layout2b = new GraphicsVertexLayout(
        [
            new MeshVertexElement(
                "POSITION",
                2,
                MeshVertexElementFormat.Float32,
                0,
                0
                ),
            new MeshVertexElement(
                "UV",
                2,
                MeshVertexElementFormat.Float32,
                8,
                1
                ),
        ], 16
        );

        _layout4 = new GraphicsVertexLayout(
        [
            new MeshVertexElement(
                "POSITION",
                3,
                MeshVertexElementFormat.Float32,
                0,
                0
                ),
            new MeshVertexElement(
                "NORMAL",
                3,
                MeshVertexElementFormat.Float32,
                12,
                1
                ),
            new MeshVertexElement(
                "UV",
                2,
                MeshVertexElementFormat.Float32,
                24,
                2
                ),
            new MeshVertexElement(
                "COLOR",
                4,
                MeshVertexElementFormat.Float32,
                32,
                3
                ),
        ], 48
        );

        _cache2 = new Dictionary<GraphicsVertexLayout, int> { [_layout2] = 42 };
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HASH CODE BENCHMARKS
    // ════════════════════════════════════════════════════════════════════════════════
    // ═══ Isolates hash calculation cost.

    [Fact]
    public void Bench_GetHashCode_2ElementLayout()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _ = _layout2.GetHashCode()
            );

        Report("[GetHashCode — 2-element layout]", profile);
    }

    [Fact]
    public void Bench_GetHashCode_4ElementLayout()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _ = _layout4.GetHashCode()
            );

        Report("[GetHashCode — 4-element layout]", profile);
    }

    // ═══ Equals — isolates equality comparison cost.

    [Fact]
    public void Bench_Equals_EqualLayouts_2Elements()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _ = _layout2.Equals(_layout2b)
            );

        Report("[Equals — equal 2-element layouts]", profile);
    }

    // ═══ Construction — one-time cost per mesh upload.

    [Fact]
    public void Bench_Construction_2ElementLayout()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            _ = new GraphicsVertexLayout(
            [
                new MeshVertexElement(
                    "POSITION",
                    2,
                    MeshVertexElementFormat.Float32,
                    0,
                    0
                    ),
                new MeshVertexElement(
                    "UV",
                    2,
                    MeshVertexElementFormat.Float32,
                    8,
                    1
                    ),
            ], 16
            );
        }
        );

        Report("[Construction — 2-element layout]", profile);
    }

    // ═══ Dict lookup — simulates per-draw pipeline cache query.

    [Fact]
    public void Bench_DictLookup_Hit_2ElementKey()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _ = _cache2.TryGetValue(_layout2, out _)
            );

        Report("[Dict lookup (hit) — 2-element key]", profile);
    }

    private void Report(string label, MicrobenchmarkHelper.ExecutionProfile profile)
        => _output.WriteLine($"{label}: {profile}");
}
