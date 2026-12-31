using Xunit;

namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

[Collection("Microbenchmarks")]
public sealed class FrameLatencySampleCollectorTests
{
    [Fact]
    public void Constructor_NegativeCapacity_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameLatencySampleCollector(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameLatencySampleCollector(-1));
    }

    [Fact]
    public void Capacity_ReflectsConstructorArgument()
    {
        var c = new FrameLatencySampleCollector(42);
        Assert.Equal(42, c.Capacity);
    }

    [Fact]
    public void InitialState_IsEmpty()
    {
        var c = new FrameLatencySampleCollector(10);
        Assert.Equal(0, c.RecordedCount);
        Assert.Equal(0, c.AttemptedCount);
        Assert.Equal(0, c.OverflowCount);
        Assert.False(c.IsFull);
    }

    [Fact]
    public void Record_SingleSample_IsStored()
    {
        var c = new FrameLatencySampleCollector(10);
        bool stored = c.Record(1_000_000L);
        Assert.True(stored);
        Assert.Equal(1, c.RecordedCount);
        Assert.Equal(1, c.AttemptedCount);
        Assert.Equal(0, c.OverflowCount);
    }

    [Fact]
    public void Record_FillsCapacity_ExactlyAtCapacity()
    {
        var c = new FrameLatencySampleCollector(5);
        for (int i = 1; i <= 5; i++)
        {
            bool stored = c.Record((long)i);
            Assert.True(stored);
        }
        Assert.True(c.IsFull);
        Assert.Equal(5, c.RecordedCount);
        Assert.Equal(0, c.OverflowCount);
    }

    [Fact]
    public void Record_BeyondCapacity_ReturnsFalseAndTracksOverflow()
    {
        var c = new FrameLatencySampleCollector(3);
        c.Record(1); c.Record(2); c.Record(3);  // fills buffer

        bool stored = c.Record(99);  // overflow
        Assert.False(stored);
        Assert.Equal(3, c.RecordedCount);   // stored count unchanged
        Assert.Equal(4, c.AttemptedCount);  // attempted increments
        Assert.Equal(1, c.OverflowCount);

        c.Record(100);
        Assert.Equal(2, c.OverflowCount);
    }

    [Fact]
    public void OnFull_InvokedExactlyOnce_WhenCapacityReached()
    {
        var c = new FrameLatencySampleCollector(3);
        int callCount = 0;
        c.OnFull = () => Interlocked.Increment(ref callCount);

        c.Record(1); c.Record(2); c.Record(3);  // third triggers OnFull
        Assert.Equal(1, callCount);

        c.Record(4);  // overflow — OnFull not called again
        Assert.Equal(1, callCount);
    }

    [Fact]
    public void ComputeReport_Empty_ReturnsInsufficient()
    {
        var c = new FrameLatencySampleCollector(10);
        var r = c.ComputeReport(warmupCount: 0);
        Assert.True(r.IsInsufficient);
    }

    [Fact]
    public void ComputeReport_AllSamplesConsumedByWarmup_ReturnsInsufficient()
    {
        var c = new FrameLatencySampleCollector(5);
        c.Record(1); c.Record(2); c.Record(3);  // 3 recorded
        var r = c.ComputeReport(warmupCount: 3);  // warmup == recorded → 0 usable
        Assert.True(r.IsInsufficient);
        Assert.Equal(3, r.WarmupSkipped);
    }

    [Fact]
    public void ComputeReport_SingleMeasurementSample_AllStatisticsEqual()
    {
        var c = new FrameLatencySampleCollector(5);
        c.Record(99); // warmup
        c.Record(500_000L); // measurement: 500 µs
        var r = c.ComputeReport(warmupCount: 1);
        Assert.Equal(1, r.SampleCount);
        Assert.Equal(500_000L, r.MinNs);
        Assert.Equal(500_000L, r.P50Ns);
        Assert.Equal(500_000L, r.P95Ns);
        Assert.Equal(500_000L, r.P99Ns);
        Assert.Equal(500_000L, r.MaxNs);
        Assert.Equal(500_000.0, r.MeanNs);
    }

    [Fact]
    public void ComputeReport_KnownData_NearestRankPercentiles()
    {
        // ═══ Sorted values 1..100 (nanoseconds)
        // ═══ p50 at index ceil(0.50 * 100) - 1 = 49 → value 50
        // ═══ p95 at index ceil(0.95 * 100) - 1 = 94 → value 95
        // ═══ p99 at index ceil(0.99 * 100) - 1 = 98 → value 99
        var c = new FrameLatencySampleCollector(100);
        for (long i = 1; i <= 100; i++)
            c.Record(i);
        var r = c.ComputeReport(warmupCount: 0);
        Assert.Equal(100, r.SampleCount);
        Assert.Equal(1L, r.MinNs);
        Assert.Equal(100L, r.MaxNs);
        Assert.Equal(50L, r.P50Ns);
        Assert.Equal(95L, r.P95Ns);
        Assert.Equal(99L, r.P99Ns);
        Assert.Equal(
            50.5,
            r.MeanNs,
            precision: 6
            );
    }

    [Fact]
    public void ComputeReport_Ordering_SortedCorrectly()
    {
        // ═══ Recorded in reverse order; must be sorted before percentile calculation
        var c = new FrameLatencySampleCollector(5);
        c.Record(500); c.Record(400); c.Record(300); c.Record(200); c.Record(100);
        var r = c.ComputeReport(warmupCount: 0);
        Assert.Equal(100L, r.MinNs);
        Assert.Equal(500L, r.MaxNs);
        Assert.Equal(300L, r.P50Ns);
    }

    [Fact]
    public void ComputeReport_ReportsOverflowCorrectly()
    {
        var c = new FrameLatencySampleCollector(3);
        c.Record(1); c.Record(2); c.Record(3);  // fills
        c.Record(4); c.Record(5);               // overflow ×2
        var r = c.ComputeReport(warmupCount: 0);
        Assert.Equal(2, r.OverflowCount);
        Assert.Equal(3, r.SampleCount);
    }

    [Fact]
    public void SingleWriterPostHocReader_VolatileFenceEnsuresVisibility()
    {
        const int Samples = 100;
        var c = new FrameLatencySampleCollector(Samples);
        using var done = new ManualResetEventSlim(false);
        c.OnFull = () => done.Set();

        var writer = new System.Threading.Thread(() =>
        {
            for (int i = 0; i < Samples; i++)
                c.Record((long)(i + 1));
        }
        ) { IsBackground = true };
        writer.Start();

        bool completed = done.Wait(TimeSpan.FromSeconds(5));
        writer.Join(TimeSpan.FromSeconds(1));
        Assert.True(completed, "OnFull was not called within timeout.");

        var report = c.ComputeReport(warmupCount: 0);
        Assert.False(report.IsInsufficient);
        Assert.Equal(Samples, report.SampleCount);
        Assert.Equal(1L, report.MinNs);
        Assert.Equal((long)Samples, report.MaxNs);
        Assert.True(report.MinNs <= report.P50Ns && report.P50Ns <= report.P99Ns && report.P99Ns <= report.MaxNs,
            "Statistics must be ordered: Min ≤ P50 ≤ P99 ≤ Max"
        );
    }
}
