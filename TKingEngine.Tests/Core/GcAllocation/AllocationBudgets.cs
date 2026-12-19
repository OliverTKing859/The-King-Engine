namespace TKingEngine.Tests.Core.GcAllocation;

/// <summary>
///     Central registry of managed-heap allocation budgets enforced by
///     <see cref="AllocationRegressionGuardTests"/>.
/// </summary>
/// <remarks>
///     <para>
///         Each constant carries a full audit record as an XML-doc comment:
///         what is measured, why the allocation is intentional (or structurally
///         unavoidable), the last measurement date, runtime version, build
///         configuration, raw measured value, and allowed tolerance above it.
///     </para>
///     <para>
///         <b>Update procedure for any budget:</b>
///         <list type="number">
///           <item>Build the solution in <c>Release</c> configuration.</item>
///           <item>
///             Run the matching test in <see cref="AllocationBaselineTests"/> via
///             <c>dotnet test -c Release --filter "&lt;TestName&gt;"</c>.
///           </item>
///           <item>Record the printed <c>bytes/call</c> value as "Measured value" below.</item>
///           <item>Set the constant to <c>measured value + tolerance</c>.</item>
///           <item>Update the doc comment (measured value, date).</item>
///           <item>Update the guard test's failure message if the budget changed.</item>
///         </list>
///     </para>
///     <para>
///         All measurements below were taken on
///         <b>net10.0 · .NET 10.0.14 · Release x64 · Windows · 2026-11-10</b>.
///     </para>
/// </remarks>
internal static class AllocationBudgets
{
    // ══════════════════════════════════════════════════════════════════════════════
    // EngineDiagnosticsStore / EngineDiagnosticsSink — intentional snapshot
    // ══════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     <b>What:</b> Per-call allocation for
    ///     <c>EngineDiagnosticsStore.PublishRender</c>,
    ///     <c>PublishGame</c>, <c>PublishPlatform</c>, and
    ///     <c>EngineDiagnosticsSink.PublishRenderSchedule</c>.<br/>
    ///     <b>Why:</b> Each call creates one <c>EngineDiagnosticsSnapshot</c> record
    ///     class for lock-free <c>Volatile.Write</c> cross-thread handoff.
    ///     The snapshot must be a reference type; it cannot be a struct.<br/>
    ///     <b>Measured:</b> 2026-11-10 · .NET 10.0.14 · Release x64 · 256 bytes/call<br/>
    ///     <b>Tolerance:</b> +64 bytes (25 % headroom for future diagnostic fields)<br/>
    ///     <b>Update:</b> Run <c>Measure_DiagnosticsStore_Publish*</c> in Release.
    ///     Record the new measured value and adjust this constant.
    /// </summary>
    public const long DiagnosticsPublish = 320;

    // ══════════════════════════════════════════════════════════════════════════════
    // EngineThreadingContext.EnterRole — intentional per-call allocation
    // ══════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     <b>What:</b> Per-call allocation for
    ///     <c>EngineThreadingContext.EnterRole</c>.<br/>
    ///     <b>Why:</b> Each call allocates a <c>RoleFrame</c> and a <c>RoleScope</c>
    ///     for thread-role tracking. The scope is returned as <c>IDisposable</c> and
    ///     must be a reference type. These allocations are architecturally required.<br/>
    ///     <b>Measured:</b> 2026-11-10 · .NET 10.0.14 · Release x64 · 80 bytes/call<br/>
    ///     <b>Tolerance:</b> +48 bytes (60 % headroom for future role-tracking fields)<br/>
    ///     <b>Update:</b> Run <c>Measure_EnterRole_Platform</c> in Release.
    ///     Record the new measured value and adjust this constant.
    /// </summary>
    public const long EnterRole = 128;

    // ══════════════════════════════════════════════════════════════════════════════
    // FrameContextSnapshot.Capture — intentional reference-type snapshot
    // ══════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     <b>What:</b> Per-call allocation for
    ///     <c>FrameContextSnapshot.Capture</c>.<br/>
    ///     <b>Why:</b> <c>FrameContextSnapshot</c> is a sealed record class used for
    ///     lock-free <c>Volatile.Write</c> Game-to-Render cross-thread frame handoff.
    ///     The snapshot must be a reference type; it cannot be a struct.<br/>
    ///     <b>Measured:</b> 2026-11-10 · .NET 10.0.14 · Release x64 · 264 bytes/call<br/>
    ///     <b>Tolerance:</b> +56 bytes (~21 % headroom for new frame fields)<br/>
    ///     <b>Update:</b> Run <c>Measure_FrameContextSnapshot_Capture</c> in Release.
    ///     Record the new measured value and adjust this constant.
    /// </summary>
    public const long FrameContextSnapshotCapture = 320;

    // ══════════════════════════════════════════════════════════════════════════════
    // RenderFrame construction — intentional allocation, ReadOnlyCollection guard
    // ══════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     <b>What:</b> Per-call allocation for
    ///     <c>new RenderFrame(snapshot, submissions)</c> where
    ///     <c>submissions</c> is a raw <c>RenderSubmission[]</c>.<br/>
    ///     <b>Why:</b> <c>RenderFrame</c> is an immutable transfer object for the
    ///     render pipeline. One allocation per rendered frame is intentional and
    ///     expected. The budget here primarily guards against the re-introduction
    ///     of the <c>ReadOnlyCollection&lt;T&gt;</c> wrapper (+24 bytes) that was
    ///     previously created inside <c>PrepareFrame</c>.<br/>
    ///     <b>Measured:</b> 2026-11-10 · .NET 10.0.14 · Release x64 · 120 bytes/call<br/>
    ///     <b>Tolerance:</b> +40 bytes (33 % headroom for new frame-tracking fields)<br/>
    ///     <b>Update:</b> Run <c>Measure_RenderFrame_New</c> in Release.
    ///     Record the measured value above and set this constant to
    ///     <c>measured + 40</c> (or a round number above that sum).
    /// </summary>
    public const long RenderFrameConstruction = 160;
}
