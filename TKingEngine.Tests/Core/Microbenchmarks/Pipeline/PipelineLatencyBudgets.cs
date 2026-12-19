namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

/// <summary>
///     Declared performance budgets for the Phase 3 frame pipeline measurements.
/// </summary>
/// <remarks>
///     <para>
///         Budgets marked INFORMATIONAL are not enforced by assertions. They are
///         established to provide reference baselines. Promote to ENFORCED after
///         two consistent Release x64 baseline runs demonstrate stability.
///     </para>
///     <para>
///         All baseline values were obtained with
///         <c>dotnet test -c Release --filter "FullyQualifiedName~Pipeline"</c>
///         on net10.0 / .NET 10.0.14 / Release x64 / Windows / 2026-11-11.
///     </para>
///     <para>
///         <b>Update procedure:</b>
///         1. Run <c>dotnet test -c Release --filter "&lt;TestName&gt;"</c> three times.
///         2. Take the median p99 from the three runs.
///         3. Set the budget to <c>median_p99 × 1.5</c>, rounded up to the nearest 500 µs.
///         4. Update the doc comment with the new measured value and date.
///     </para>
/// </remarks>
internal static class PipelineLatencyBudgets
{
    // ══════════════════════════════════════════════════════════════════════════════
    // Game Thread — INFORMATIONAL until baseline stability demonstrated
    // ══════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     p99 elapsed duration for one complete game frame (PreTick + Tick + FixedTick × N +
    ///     PostTick + PrepareFrame), measured as <c>GameDiagnostics.UpdateDurationMs</c>.
    ///     <b>Status: INFORMATIONAL.</b> Promote to ENFORCED after two consistent baseline runs.
    ///     <br/>Measured (run 1): p99 = 0.012ms — net10.0 / Release x64 / Windows / 2026-11-11.
    ///     Needs one more consistent run before promoting.
    /// </summary>
    public const double GameUpdateDurationP99Ms = double.MaxValue;

    // ══════════════════════════════════════════════════════════════════════════════
    // Render Thread — INFORMATIONAL (synthetic graphics only)
    // ══════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     p99 elapsed duration for one complete render execution on the Render Thread,
    ///     measured as <c>RenderDiagnostics.ExecutionDurationMs</c> (from RenderThreadRuntime).
    ///     <b>Status: INFORMATIONAL. SYNTHETIC: uses StubGraphicsManager, not Vulkan.</b>
    ///     <br/>Measured (run 1): p99 = 0.012ms — net10.0 / Release x64 / Windows / 2026-11-11.
    ///     Needs one more consistent run before promoting.
    /// </summary>
    public const double RenderExecutionDurationP99Ms = double.MaxValue;

    // ══════════════════════════════════════════════════════════════════════════════
    // PrepareFrame → Render — INFORMATIONAL
    // ══════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     p99 elapsed time from game frame creation (<c>RenderFrame.CreatedTimestamp</c>)
    ///     to first observation by the Render Thread (<c>RenderDiagnostics.HandoffLatencyMs</c>).
    ///     <b>Status: INFORMATIONAL. SYNTHETIC: uses StubGraphicsManager, not Vulkan.</b>
    ///     <br/>Measured (run 1): p99 = 16.239ms — net10.0 / Release x64 / Windows / 2026-11-11.
    ///     (High p99 reflects scheduler interleaving at 500 Hz; stable Mean = 7.680ms, P50 = 0.027ms.)
    ///     Needs one more consistent run before promoting.
    /// </summary>
    public const double HandoffLatencyP99Ms = double.MaxValue;
}
