namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

/// <summary>
///     Statistics computed from a <see cref="FrameLatencySampleCollector"/> sample set.
///     Percentiles use the nearest-rank method: index = ceil(p × n) - 1, clamped to [0, n-1].
/// </summary>
internal sealed class LatencyReport
{
    // ── Insufficient factory ────────────────────────────────────────────────
    public static LatencyReport Insufficient(int attemptedCount, int warmupCount,
        int overflowCount, string reason) => new()
    {
        IsInsufficient     = true,
        InsufficientReason = reason,
        SampleCount        = 0,
        WarmupSkipped      = warmupCount,
        OverflowCount      = overflowCount,
        AttemptedCount     = attemptedCount,
        MinNs = 0, MeanNs = 0, P50Ns = 0, P95Ns = 0, P99Ns = 0, MaxNs = 0,
    };

    // ── State ───────────────────────────────────────────────────────────────
    public bool    IsInsufficient     { get; init; }
    public string? InsufficientReason { get; init; }

    public int SampleCount    { get; init; }   // samples used for statistics
    public int WarmupSkipped  { get; init; }   // warm-up samples excluded
    public int OverflowCount  { get; init; }   // samples attempted beyond capacity
    public int AttemptedCount { get; init; }   // recorded + overflow

    // ── Statistics (nanoseconds) ────────────────────────────────────────────
    public long   MinNs  { get; init; }
    public double MeanNs { get; init; }
    public long   P50Ns  { get; init; }
    public long   P95Ns  { get; init; }
    public long   P99Ns  { get; init; }
    public long   MaxNs  { get; init; }

    // ── Convenience (milliseconds) ──────────────────────────────────────────
    public double MinMs  => MinNs  / 1_000_000.0;
    public double MeanMs => MeanNs / 1_000_000.0;
    public double P50Ms  => P50Ns  / 1_000_000.0;
    public double P95Ms  => P95Ns  / 1_000_000.0;
    public double P99Ms  => P99Ns  / 1_000_000.0;
    public double MaxMs  => MaxNs  / 1_000_000.0;

    // ── Formatting ──────────────────────────────────────────────────────────
    public string Format(string label)
    {
        if (IsInsufficient)
            return $"[{label}] INSUFFICIENT: {InsufficientReason} " +
                   $"(attempted={AttemptedCount}, warmup={WarmupSkipped}, overflow={OverflowCount})";

        return $"[{label}] n={SampleCount} (warmup={WarmupSkipped}, overflow={OverflowCount})\n" +
               $"  Min={MinMs:F3}ms  Mean={MeanMs:F3}ms  " +
               $"P50={P50Ms:F3}ms  P95={P95Ms:F3}ms  P99={P99Ms:F3}ms  Max={MaxMs:F3}ms";
    }
}
