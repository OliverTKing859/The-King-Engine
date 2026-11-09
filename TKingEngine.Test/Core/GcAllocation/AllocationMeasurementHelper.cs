namespace TKingEngine.Test.Core.GcAllocation;

/// <summary>
///     Utility that measures managed heap bytes allocated by a delegate on the current thread.
///     Uses <see cref="GC.GetAllocatedBytesForCurrentThread"/> so measurements are
///     thread-local and not affected by concurrent activity on other threads.
/// </summary>
internal static class AllocationMeasurementHelper
{
    /// <summary>
    ///     Runs <paramref name="action"/> once as a JIT warmup pass, then measures its
    ///     allocation in bytes over <paramref name="iterations"/> repeated calls.
    ///     Returns the allocation per single call (total / iterations).
    /// </summary>
    public static long MeasureBytesPerCall(Action action, int iterations = 1000)
    {
        // ── Warmup: ensure JIT compilation and static initializers fire before measuring.
        action();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true);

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
    public static long MeasureSingleCallBytes(Action action)
    {
        action();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true);

        long before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
