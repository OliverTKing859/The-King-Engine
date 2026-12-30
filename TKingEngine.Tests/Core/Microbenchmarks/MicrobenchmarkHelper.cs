namespace TKingEngine.Tests.Core.Microbenchmarks;

/// <summary>
///     CPU timing and allocation measurement utility for engine microbenchmarks.
/// </summary>
/// <remarks>
///     <para>
///         Measurement methodology:
///         <list type="number">
///           <item>One warmup call to trigger JIT compilation and static initializers.</item>
///           <item>Forced full-generation GC collection to minimize noise from prior tests.</item>
///           <item>Thread-local allocation snapshot via <see cref="GC.GetAllocatedBytesForCurrentThread"/>.</item>
///           <item><see cref="System.Diagnostics.Stopwatch.GetTimestamp"/>-bracketed measurement loop.</item>
///           <item>Per-call averages computed by dividing totals by iteration count.</item>
///         </list>
///     </para>
///     <para>
///         <b>Resolution note:</b> <see cref="System.Diagnostics.Stopwatch.Frequency"/> on Windows
///         is typically 10 MHz (100 ns resolution) or higher. Operations faster than ~10 ns may
///         show as 0 ns or be dominated by loop overhead at the default iteration count.
///         Increase <c>iterations</c> for sub-nanosecond candidates or use
///         <see cref="AllocationMeasurementHelper"/> for allocation-only measurements.
///     </para>
///     <para>
///         <b>JIT optimization note:</b> In Release configuration the JIT may devirtualize and
///         inline interface calls, eliminating work on no-op stubs as dead code. Use
///         non-trivially-inlinable targets (e.g., a logger that stores its last message)
///         when measuring the enabled execution path.
///     </para>
///     <para>
///         All Release baselines use
///         <c>dotnet test -c Release --filter "FullyQualifiedName~Microbenchmarks"</c>
///         against <c>net10.0 / .NET 10.0.14 / x64</c>.
///     </para>
/// </remarks>
internal static class MicrobenchmarkHelper
{
    private static readonly double NsPerTick =
        1_000_000_000.0 / System.Diagnostics.Stopwatch.Frequency;

    /// <summary>
    ///     Measures nanoseconds per call over <paramref name="iterations"/> repeated invocations.
    /// </summary>
    /// <param name="action">The operation to measure.</param>
    /// <param name="iterations">
    ///     Number of measurement iterations. Use ≥10 000 for sub-microsecond operations.
    ///     Defaults to 10 000.
    /// </param>
    public static long MeasureNanosecondsPerCall(Action action, int iterations = 10_000)
    {
        // ═══ Warmup: trigger JIT compilation and static initializers.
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

        long before = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int i = 0; i < iterations; i++)
            action();
        long after = System.Diagnostics.Stopwatch.GetTimestamp();

        double totalNs = (after - before) * NsPerTick;

        return (long)(totalNs / iterations);
    }

    /// <summary>
    ///     Measures both nanoseconds per call and bytes allocated per call in a single pass.
    ///     Returns a combined <see cref="ExecutionProfile"/>.
    /// </summary>
    /// <param name="action">The operation to measure.</param>
    /// <param name="iterations">Measurement iterations. Defaults to 10 000.</param>
    public static ExecutionProfile MeasureProfile(Action action, int iterations = 10_000)
    {
        // ═══ Warmup: trigger JIT compilation and static initializers.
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

        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        long timeBefore  = System.Diagnostics.Stopwatch.GetTimestamp();

        for (int i = 0; i < iterations; i++)
            action();

        long timeAfter  = System.Diagnostics.Stopwatch.GetTimestamp();
        long allocAfter = GC.GetAllocatedBytesForCurrentThread();

        double totalNs = (timeAfter - timeBefore) * NsPerTick;

        return new ExecutionProfile(
            NanosPerCall: (long)(totalNs / iterations),
            BytesPerCall: (allocAfter - allocBefore) / iterations
            );
    }

    /// <summary>
    ///     Combined timing and allocation result for one benchmark operation.
    /// </summary>
    /// <param name="NanosPerCall">Mean nanoseconds per call.</param>
    /// <param name="BytesPerCall">Mean managed heap bytes allocated per call.</param>
    public readonly record struct ExecutionProfile(long NanosPerCall, long BytesPerCall)
    {
        public override string ToString()
            => $"{NanosPerCall} ns/call | {BytesPerCall} bytes/call";
    }
}
