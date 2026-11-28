using System.Globalization;
using System.Text;

namespace Kea.Benchmarks;

public enum Change
{
    Same,
    Better,
    Worse,
    New,
    Missing,
}

public sealed record MetricComparison(string Entry, string Metric, double? Base, double? Head, Change Change)
{
    public double? Ratio => Base is > 0 && Head is { } head ? head / Base.Value : null;
}

/// <summary>Compares the medians of 2 runs. A metric is worse when the head is more than <see cref="Threshold"/>
/// slower or larger than the base, and the difference is also more than the metric's noise floor.</summary>
public sealed record Comparison(IReadOnlyList<MetricComparison> Rows, double Threshold)
{
    public bool HasRegression => Rows.Any(r => r.Change == Change.Worse);

    /// <summary>Differences below these values are noise, whatever the ratio.</summary>
    public static double NoiseFloor(string metric) =>
        metric.EndsWith("_ms", StringComparison.Ordinal) ? 5
        : metric.EndsWith("_mb", StringComparison.Ordinal) ? 2
        : 0;

    public static Comparison Create(RunResult baseline, RunResult head, double threshold)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(threshold);
        var rows = new List<MetricComparison>();
        foreach (var headEntry in head.Entries)
        {
            var baseEntry = baseline.Entries.FirstOrDefault(e => e.Name == headEntry.Name);
            foreach (var (metric, summary) in headEntry.Metrics)
            {
                if (baseEntry is null || !baseEntry.Metrics.TryGetValue(metric, out var baseSummary))
                {
                    rows.Add(new MetricComparison(headEntry.Name, metric, null, summary.Median, Change.New));
                    continue;
                }

                rows.Add(new MetricComparison(
                    headEntry.Name,
                    metric,
                    baseSummary.Median,
                    summary.Median,
                    Classify(metric, baseSummary.Median, summary.Median, threshold)));
            }
        }

        foreach (var baseEntry in baseline.Entries.Where(b => head.Entries.All(h => h.Name != b.Name)))
        {
            rows.Add(new MetricComparison(baseEntry.Name, "*", null, null, Change.Missing));
        }

        return new Comparison(rows, threshold);
    }

    public static Change Classify(string metric, double baseValue, double headValue, double threshold)
    {
        var delta = headValue - baseValue;
        var floor = NoiseFloor(metric);
        if (delta > floor && headValue > baseValue * (1 + threshold))
        {
            return Change.Worse;
        }

        if (-delta > floor && headValue < baseValue * (1 - threshold))
        {
            return Change.Better;
        }

        return Change.Same;
    }

    public string ToMarkdown()
    {
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"### Benchmarks: {(HasRegression ? "regression found" : "no regression")}");
        text.AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"A metric is worse when the head is more than {Threshold * 100:F0}% higher than the base and above its noise floor (5 ms, 2 MB).");
        text.AppendLine();
        text.AppendLine("| Entry | Metric | Base | Head | Change |");
        text.AppendLine("|---|---|---:|---:|---|");
        foreach (var row in Rows)
        {
            var ratio = row.Ratio is { } r ? $" ({r - 1:+0.0%;-0.0%;0.0%})" : "";
            text.AppendLine(CultureInfo.InvariantCulture,
                $"| {row.Entry} | {row.Metric} | {Format(row.Base)} | {Format(row.Head)} | {row.Change}{ratio} |");
        }

        return text.ToString();
    }

    private static string Format(double? value) => value is { } v ? v.ToString("F1", CultureInfo.InvariantCulture) : "-";
}
