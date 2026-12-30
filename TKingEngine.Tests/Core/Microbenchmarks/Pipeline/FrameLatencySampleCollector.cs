namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

/// <summary>
///     Fixed-capacity, append-only sample buffer for recording per-frame elapsed-time 
///     measurements from a single writer thread.
/// </summary>
/// <remarks>
///     <para>
///         <b>Contract:</b> One writer thread calls <see cref="Record"/> during measurement.
///         One reader calls <see cref="ComputeReport"/> only after the writer thread has
///         stopped or signaled completion. No lock is required; the
///         <c>Volatile.Write</c>/<c>Volatile.Read</c> fence on <see cref="_writeIndex"/>
///         guarantees visibility between writer and post-hoc reader.
///     </para>
///     <para>
///         <b>Overflow:</b> When capacity is reached, additional <see cref="Record"/> calls
///         return <c>false</c> and increment <see cref="AttemptedCount"/> so the caller
///         knows measurement is complete. Overflow is never silent.
///     </para>
/// </remarks>
internal sealed class FrameLatencySampleCollector
{
    private readonly long[] _samples;
    private          int    _writeIndex;    // written only by writer thread; read by reader after writer stops

    /// <summary>
    ///     Optional action invoked exactly once from the writer thread when capacity is first
    ///     reached. Use to signal a <see cref="System.Threading.ManualResetEventSlim"/> so
    ///     the test thread knows collection is complete.
    /// </summary>
    public Action? OnFull { get; set; }

    public int Capacity => _samples.Length;

    /// <summary>Samples actually stored (≤ Capacity).</summary>
    public int RecordedCount => Math.Min(Volatile.Read(ref _writeIndex), _samples.Length);

    /// <summary>Total Record() calls, including those that overflowed.</summary>
    public int AttemptedCount => Volatile.Read(ref _writeIndex);

    /// <summary>Calls that exceeded capacity (AttemptedCount - Capacity, clamped to 0).</summary>
    public int OverflowCount => Math.Max(0, Volatile.Read(ref _writeIndex) - _samples.Length);

    /// <summary>True when the sample buffer is full.</summary>
    public bool IsFull => Volatile.Read(ref _writeIndex) >= _samples.Length;

    public FrameLatencySampleCollector(int capacity)
    {
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                "Capacity must be positive."
                );

        _samples = new long[capacity];
    }

    /// <summary>
    ///     Records one nanosecond sample. No allocation, no locking.
    ///     Returns true if stored; false if capacity was already reached.
    /// </summary>
    public bool Record(long nanoseconds)
    {
        int idx = _writeIndex;      // writer-thread local read — safe, single writer
        if (idx >= _samples.Length)
        {
            Volatile.Write(ref _writeIndex, idx + 1);   // track overflow

            return false;
        }

        _samples[idx] = nanoseconds;
        int next = idx + 1;
        Volatile.Write(ref _writeIndex, next);           // release fence: sample visible before index
        if (next == _samples.Length)
            OnFull?.Invoke();                            // exact capacity reached — fire once

        return true;
    }

    /// <summary>
    ///     Computes statistics over recorded samples, excluding the first
    ///     <paramref name="warmupCount"/> as warm-up. Called post-hoc by the reader thread.
    /// </summary>
    /// <param name="warmupCount">Samples to skip from the start. Default 100.</param>
    public LatencyReport ComputeReport(int warmupCount = 100)
    {
        int recorded = RecordedCount;   // acquire fence: sees all samples before final index write
        int overflow = OverflowCount;

        if (recorded == 0)
            return LatencyReport.Insufficient(recorded, warmupCount, overflow,
                "No samples were recorded."
            );

        int usable = recorded - warmupCount;
        if (usable <= 0)
            return LatencyReport.Insufficient(recorded, warmupCount, overflow,
                $"All {recorded} recorded samples were consumed by warm-up ({warmupCount} requested). " +
                "Increase sample capacity or reduce warm-up count."
            );

        // ═══ Sort a temporary copy — never mutate _samples.
        long[] working = new long[usable];
        Array.Copy(
            _samples,
            warmupCount,
            working,
            0,
            usable
            );
        Array.Sort(working);

        long min = working[0];
        long max = working[usable - 1];
        double mean = 0;
        for (int i = 0; i < usable; i++)
            mean += working[i];
        mean /= usable;

        static long Percentile(long[] sorted, double pct)
        {
            int idx = (int)Math.Ceiling(pct * sorted.Length) - 1;
            idx = Math.Max(0, Math.Min(idx, sorted.Length - 1));

            return sorted[idx];
        }

        return new LatencyReport
        {
            SampleCount    = usable,
            WarmupSkipped  = warmupCount,
            OverflowCount  = overflow,
            MinNs          = min,
            MeanNs         = mean,
            P50Ns          = Percentile(working, 0.50),
            P95Ns          = Percentile(working, 0.95),
            P99Ns          = Percentile(working, 0.99),
            MaxNs          = max,
        };
    }
}
