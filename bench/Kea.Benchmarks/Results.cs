using Kea.Tooling;

namespace Kea.Benchmarks;

/// <summary>1 measurement of 1 corpus entry, made in its own process.</summary>
/// <param name="Metrics">Lower is better for each metric: time in ms, memory in MB.</param>
/// <param name="Info">Counts that describe the entry, such as projects and documents. They are not compared.</param>
public sealed record Sample(
    IReadOnlyDictionary<string, double> Metrics,
    IReadOnlyDictionary<string, double> Info,
    IReadOnlyList<string> Errors);

public sealed record MetricSummary(double Median, double Min, double Max, IReadOnlyList<double> Samples)
{
    public static MetricSummary From(IReadOnlyList<double> samples) =>
        new(Stats.Median(samples), samples.Min(), samples.Max(), samples);
}

public sealed record EntryResult(
    string Name,
    IReadOnlyDictionary<string, MetricSummary> Metrics,
    IReadOnlyDictionary<string, double> Info,
    IReadOnlyList<string> Errors)
{
    public static EntryResult From(string name, IReadOnlyList<Sample> samples)
    {
        var metrics = samples
            .SelectMany(s => s.Metrics)
            .GroupBy(m => m.Key, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => MetricSummary.From([.. g.Select(m => m.Value)]), StringComparer.Ordinal);
        var info = samples.Count > 0 ? samples[^1].Info : new Dictionary<string, double>();
        var errors = samples.SelectMany(s => s.Errors).Distinct(StringComparer.Ordinal).ToList();
        return new EntryResult(name, metrics, info, errors);
    }
}

/// <param name="Subject">What was measured. In phase 0 this is plain Roslyn MSBuildWorkspace, the baseline Kea must beat.</param>
public sealed record RunResult(
    string Subject,
    string Machine,
    string Runtime,
    string OperatingSystem,
    DateTimeOffset Started,
    int Iterations,
    IReadOnlyList<EntryResult> Entries);
