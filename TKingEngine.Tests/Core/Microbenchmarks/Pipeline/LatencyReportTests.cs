using Xunit;

namespace TKingEngine.Tests.Core.Microbenchmarks.Pipeline;

[Collection("Microbenchmarks")]
public sealed class LatencyReportTests
{
    [Fact]
    public void Insufficient_Factory_SetsFlags()
    {
        var r = LatencyReport.Insufficient(
            5,
            3,
            1,
            "test reason"
            );
        Assert.True(r.IsInsufficient);
        Assert.Equal("test reason", r.InsufficientReason);
        Assert.Equal(0, r.SampleCount);
        Assert.Equal(3, r.WarmupSkipped);
        Assert.Equal(1, r.OverflowCount);
        Assert.Equal(5, r.AttemptedCount);
    }

    [Fact]
    public void MsConversions_CorrectlyScaleFromNanoseconds()
    {
        var c = new FrameLatencySampleCollector(1);
        c.Record(2_000_000L);  // 2 ms
        var r = c.ComputeReport(warmupCount: 0);
        Assert.Equal(
            2.0,
            r.MinMs,
            precision: 6
            );
        Assert.Equal(
            2.0,
            r.MaxMs,
            precision: 6
            );
        Assert.Equal(
            2.0,
            r.P50Ms,
            precision: 6
            );
    }

    [Fact]
    public void Format_InsufficientReport_ContainsInsuffficientLabel()
    {
        var r = LatencyReport.Insufficient(
            2,
            5,
            0,
            "not enough"
            );
        string formatted = r.Format("TestLabel");
        Assert.Contains("INSUFFICIENT", formatted);
        Assert.Contains("TestLabel", formatted);
    }

    [Fact]
    public void Format_NormalReport_ContainsAllStatistics()
    {
        var c = new FrameLatencySampleCollector(10);
        for (int i = 1; i <= 10; i++)
            c.Record((long)i * 1_000_000);
        var r = c.ComputeReport(warmupCount: 0);
        string formatted = r.Format("SomeMetric");
        Assert.Contains("SomeMetric", formatted);
        Assert.Contains("Min=", formatted);
        Assert.Contains("P50=", formatted);
        Assert.Contains("P99=", formatted);
        Assert.Contains("Max=", formatted);
    }
}
