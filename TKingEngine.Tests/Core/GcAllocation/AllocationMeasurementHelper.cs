namespace TKingEngine.Tests.Core.GcAllocation;

/// <summary>
///     Measures managed heap bytes allocated by a delegate on the current thread.
///     Uses <see cref="GC.GetAllocatedBytesForCurrentThread"/> so measurements are
///     thread-local and not affected by concurrent GC activity on other threads.
/// </summary>
/// <remarks>
///     <para>
///         <b>JIT optimization warning:</b> In Release configuration the JIT may
///         devirtualize and inline interface dispatch, then eliminate string-building
///         or object construction as dead code when the target method has an empty
///         body (e.g., a no-op stub logger). Measurements against
///         production-representative implementations are not subject to this
///         elimination. Baseline tests that show unexpectedly lower allocations in
///         Release should be re-evaluated with a non-trivially-inlinable target.
///     </para>
///     <para>
///         <b>Measurement granularity:</b> The CLR allocates in multiples of
///         8 bytes (minimum object size 24 bytes on 64-bit). Small objects may
///         appear rounded up; that rounding is normal and expected.
///     </para>
///     <para>
///         All Release measurements in <see cref="AllocationBudgets"/> were produced
///         with <c>dotnet test -c Release</c> against
///         <c>net10.0 / .NET 10.0.14 / x64</c>.
///     </para>
/// </remarks>
internal static class AllocationMeasurementHelper
{
    /// <summary>
    ///     Runs <paramref name="action"/> once as a JIT warmup pass, then measures its
    ///     allocation in bytes over <paramref name="iterations"/> repeated calls.
    ///     Returns the allocation per single call (total / iterations).
    /// </summary>
    /// <param name="action">The operation to measure.</param>
    /// <param name="iterations">
    ///     Number of measurement iterations. Higher values reduce noise for cheap
    ///     operations. Defaults to 1 000.
    /// </param>
    public static long MeasureBytesPerCall(Action action, int iterations = 1000)
    {
        // ═══ Warmup: ensure JIT compilation and static initializers fire before measuring.
        action();
        GC.Collect(
            2,
            GCCollectionMode.Forced,
            blocking: true
            );
        GC.WaitForPendingFinalizers();
        GC.Collect(
            2,
            GCCollectionMode.Forced,
            blocking: true
            );

        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int i = 0; i < iterations; i++)
            action();

        long after = GC.GetAllocatedBytesForCurrentThread();

        return (after - before) / iterations;
    }

    /// <summary>
    ///     Runs the warmup then measures a single call, returning the raw byte delta.
    ///     Use when the operation is expensive and repeated calls would dominate.
    /// </summary>
    /// <param name="action">The operation to measure.</param>
    public static long MeasureSingleCallBytes(Action action)
    {
        action();
        GC.Collect(
            2,
            GCCollectionMode.Forced,
            blocking: true
            );
        GC.WaitForPendingFinalizers();
        GC.Collect(
            2,
            GCCollectionMode.Forced,
            blocking: true
            );

        long before = GC.GetAllocatedBytesForCurrentThread();
        action();

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
