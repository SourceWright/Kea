using Kea.Benchmarks;

namespace Kea.Benchmarks.Tests;

public class ComparisonTests
{
    [Theory]
    [InlineData("open_ms", 1000, 1200, Change.Worse)]
    [InlineData("open_ms", 1000, 1050, Change.Same)]
    [InlineData("open_ms", 1000, 800, Change.Better)]
    [InlineData("open_ms", 2, 4, Change.Same)] // 100% slower, but 2 ms is below the 5 ms noise floor.
    [InlineData("managed_mb", 10, 13, Change.Worse)]
    [InlineData("managed_mb", 10, 11.5, Change.Same)] // Below the 2 MB noise floor.
    public void Classify_uses_the_threshold_and_the_noise_floor(string metric, double baseValue, double headValue, Change expected) =>
        Assert.Equal(expected, Comparison.Classify(metric, baseValue, headValue, threshold: 0.10));

    [Fact]
    public void Create_marks_new_and_missing_entries_and_finds_a_regression()
    {
        var baseline = Run(("a", "open_ms", 1000), ("gone", "open_ms", 100));
        var head = Run(("a", "open_ms", 1300), ("b", "open_ms", 50));

        var comparison = Comparison.Create(baseline, head, 0.10);

        Assert.True(comparison.HasRegression);
        Assert.Contains(comparison.Rows, r => r is { Entry: "a", Change: Change.Worse });
        Assert.Contains(comparison.Rows, r => r is { Entry: "b", Change: Change.New });
        Assert.Contains(comparison.Rows, r => r is { Entry: "gone", Change: Change.Missing });
        Assert.Contains("| a | open_ms | 1000.0 | 1300.0 | Worse (+30.0%) |", comparison.ToMarkdown(), StringComparison.Ordinal);
    }

    [Fact]
    public void Create_finds_no_regression_when_the_runs_are_equal()
    {
        var run = Run(("a", "open_ms", 1000), ("a", "managed_mb", 50));
        Assert.False(Comparison.Create(run, run, 0.10).HasRegression);
    }

    private static RunResult Run(params (string Entry, string Metric, double Median)[] values) =>
        new(
            "test",
            "machine",
            "runtime",
            "os",
            DateTimeOffset.UnixEpoch,
            1,
            [.. values.GroupBy(v => v.Entry).Select(g => new EntryResult(
                g.Key,
                g.ToDictionary(v => v.Metric, v => MetricSummary.From([v.Median])),
                new Dictionary<string, double>(),
                []))]);
}
