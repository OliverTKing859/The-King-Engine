using TKingEngine.Core.Threading;
using TKingEngine.Internal.Core.Threading;
using Xunit;
using Xunit.Abstractions;

namespace TKingEngine.Tests.Core.Microbenchmarks.Threading;

/// <summary>
///     CPU microbenchmarks for <see cref="EngineThreadingContext"/> role scope operations.
///
///     Measures: EnterRole cost, scope dispose cost, nested scopes, role validation.
///     All timings are nanoseconds per call, measured in Release configuration.
/// </summary>
[Collection("Microbenchmarks")]
public sealed class EnterRoleBenchmarks : IDisposable
{
    private readonly ITestOutputHelper _output;
    private readonly EngineThreadingContext _threading;

    public EnterRoleBenchmarks(ITestOutputHelper output)
    {
        _output = output;
        _threading = new EngineThreadingContext();
        _threading.Start();
        // Establish Platform affinity on this thread before benchmarking.
        using (_threading.EnterRole(ThreadRole.Platform)) { }
    }

    public void Dispose() => _threading.Dispose();

    private void Report(string label, MicrobenchmarkHelper.ExecutionProfile profile)
        => _output.WriteLine($"{label}: {profile}");

    // ══════════════════════════════════════════════════════════════════════════════
    // Non-nested EnterRole + Dispose — most common per-callback path
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_EnterRole_Platform_Dispose()
    {
        // Prime: establish Platform owner on this thread.
        using (_threading.EnterRole(ThreadRole.Platform)) { }

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using IDisposable scope = _threading.EnterRole(ThreadRole.Platform);
        });

        Report("[EnterRole(Platform) + Dispose — non-nested]", profile);
    }

    [Fact]
    public void Bench_EnterRole_Game_Dispose()
    {
        using (_threading.EnterRole(ThreadRole.Game)) { }

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using IDisposable scope = _threading.EnterRole(ThreadRole.Game);
        });

        Report("[EnterRole(Game) + Dispose — non-nested]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // Nested role scopes — game callback inside platform callback
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_EnterRole_Nested_Platform_Game()
    {
        using (_threading.EnterRole(ThreadRole.Platform)) { }
        using (_threading.EnterRole(ThreadRole.Game)) { }

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using IDisposable outer = _threading.EnterRole(ThreadRole.Platform);
            using IDisposable inner = _threading.EnterRole(ThreadRole.Game);
        });

        Report("[EnterRole(Platform) → EnterRole(Game) nested]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // RequireRole — validation call in hot paths
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_RequireRole_Platform_WhenRoleActive()
    {
        using IDisposable scope = _threading.EnterRole(ThreadRole.Platform);

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _threading.RequireRole(ThreadRole.Platform));

        Report("[RequireRole(Platform) — role active, success path]", profile);
    }

    [Fact]
    public void Bench_RequireRole_Game_WhenRoleActive()
    {
        using IDisposable scope = _threading.EnterRole(ThreadRole.Game);

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _threading.RequireRole(ThreadRole.Game));

        Report("[RequireRole(Game) — role active, success path]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // IsRoleOwnerThread — read-only affinity check used in render guards
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_IsRoleOwnerThread_Platform_WhenOwner()
    {
        // Establishes Platform ownership.
        using (_threading.EnterRole(ThreadRole.Platform)) { }

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _threading.IsRoleOwnerThread(ThreadRole.Platform));

        Report("[IsRoleOwnerThread(Platform) — current thread is owner]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // CurrentRole property — ThreadStatic frame check
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_CurrentRole_WhenNoRoleActive()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => { var _ = _threading.CurrentRole; });

        Report("[CurrentRole property — no role active (Unknown)]", profile);
    }

    [Fact]
    public void Bench_CurrentRole_WhenRoleActive()
    {
        using IDisposable scope = _threading.EnterRole(ThreadRole.Platform);

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => { var _ = _threading.CurrentRole; });

        Report("[CurrentRole property — Platform role active]", profile);
    }
}
