using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Kea.Tooling;

namespace Kea.Benchmarks;

public static class Runner
{
    public const string Subject = "roslyn-msbuildworkspace";

    public static async Task PrepareAsync(
        string repositoryRoot,
        IReadOnlyList<CorpusEntry> entries,
        TextWriter log,
        CancellationToken cancellationToken)
    {
        foreach (var entry in entries)
        {
            var root = entry.RootIn(repositoryRoot);
            if (!entry.IsSelf)
            {
                await Git.CheckoutAsync(entry.Repository!, entry.Commit!, root, log, cancellationToken);
            }

            log.WriteLine($"[{entry.Name}] dotnet restore {entry.Solution}");
            await Processes.RunAsync("dotnet", ["restore", entry.SolutionIn(repositoryRoot)], root, log, cancellationToken);
        }
    }

    public static async Task<RunResult> RunAsync(
        string repositoryRoot,
        IReadOnlyList<CorpusEntry> entries,
        int iterations,
        int warmRuns,
        TextWriter log,
        CancellationToken cancellationToken)
    {
        var started = DateTimeOffset.UtcNow;
        var results = new List<EntryResult>();
        foreach (var entry in entries)
        {
            var samples = new List<Sample>();
            for (var i = 1; i <= iterations; i++)
            {
                log.WriteLine($"[{entry.Name}] iteration {i} of {iterations}");
                samples.Add(await MeasureInChildAsync(entry, repositoryRoot, warmRuns, log, cancellationToken));
            }

            var result = EntryResult.From(entry.Name, samples);
            foreach (var error in result.Errors)
            {
                log.WriteLine($"[{entry.Name}] warning: {error}");
            }

            results.Add(result);
        }

        return new RunResult(
            Subject,
            Environment.MachineName,
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.OSDescription,
            started,
            iterations,
            results);
    }

    private static async Task<Sample> MeasureInChildAsync(
        CorpusEntry entry,
        string repositoryRoot,
        int warmRuns,
        TextWriter log,
        CancellationToken cancellationToken)
    {
        var self = Environment.ProcessPath ?? throw new InvalidOperationException("The process path is not known.");
        var arguments = new List<string>();
        if (Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            arguments.Add(typeof(Runner).Assembly.Location);
        }

        arguments.AddRange(["measure", "--solution", entry.SolutionIn(repositoryRoot), "--warm-runs", warmRuns.ToString(CultureInfo.InvariantCulture)]);
        foreach (var symbol in entry.Symbols ?? [])
        {
            arguments.AddRange(["--symbol", symbol]);
        }

        var result = await Processes.ExecAsync(self, arguments, entry.RootIn(repositoryRoot), null, log, cancellationToken);
        var line = result.StandardOutput
            .Split('\n')
            .Select(l => l.Trim())
            .LastOrDefault(l => l.StartsWith(Measure.Marker, StringComparison.Ordinal));
        if (result.ExitCode != 0 || line is null)
        {
            throw new InvalidOperationException($"[{entry.Name}] the measure process failed with exit code {result.ExitCode}.");
        }

        return JsonSerializer.Deserialize<Sample>(line[Measure.Marker.Length..], Json.Options)
            ?? throw new InvalidDataException($"[{entry.Name}] the measure process wrote an empty sample.");
    }
}
