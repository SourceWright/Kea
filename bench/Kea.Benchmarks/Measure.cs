using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.MSBuild;

namespace Kea.Benchmarks;

/// <summary>Measures plain Roslyn: MSBuildWorkspace opens the solution, every project compiles, then find usages runs.
/// This runs in a child process, so each sample starts cold.</summary>
public static class Measure
{
    /// <summary>The child writes its sample as JSON on 1 stdout line after this marker.</summary>
    public const string Marker = "KEA-SAMPLE:";

    public static async Task<Sample> RunAsync(
        string solutionPath,
        IReadOnlyList<string> symbols,
        int warmRuns,
        TextWriter log,
        CancellationToken cancellationToken)
    {
        var metrics = new Dictionary<string, double>(StringComparer.Ordinal);
        var info = new Dictionary<string, double>(StringComparer.Ordinal);
        var errors = new List<string>();

        var watch = Stopwatch.StartNew();
        using var workspace = MSBuildWorkspace.Create();
        var solution = await workspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken);
        metrics["open_ms"] = watch.Elapsed.TotalMilliseconds;

        var failures = workspace.Diagnostics.Where(d => d.Kind == WorkspaceDiagnosticKind.Failure).ToList();
        info["workspace_failures"] = failures.Count;
        errors.AddRange(failures.Take(10).Select(d => d.Message));
        info["projects"] = solution.ProjectIds.Count;
        info["documents"] = solution.Projects.Sum(p => p.DocumentIds.Count);
        log.WriteLine($"Opened {info["projects"]} projects in {metrics["open_ms"]:F0} ms.");

        watch.Restart();
        var compilations = new List<Compilation>();
        foreach (var project in solution.Projects)
        {
            if (await project.GetCompilationAsync(cancellationToken) is { } compilation)
            {
                compilations.Add(compilation);
            }
        }

        metrics["compile_ms"] = watch.Elapsed.TotalMilliseconds;

        if (symbols.Count > 0)
        {
            double cold = 0, warm = 0, references = 0;
            foreach (var id in symbols)
            {
                var symbol = compilations
                    .Select(c => DocumentationCommentId.GetFirstSymbolForDeclarationId(id, c))
                    .FirstOrDefault(s => s is not null && s.Locations.Any(l => l.IsInSource));
                if (symbol is null)
                {
                    errors.Add($"The symbol {id} is not in the solution's source.");
                    continue;
                }

                watch.Restart();
                var found = await SymbolFinder.FindReferencesAsync(symbol, solution, cancellationToken);
                cold += watch.Elapsed.TotalMilliseconds;
                references += found.Sum(r => r.Locations.Count());

                var runs = new List<double>(warmRuns);
                for (var i = 0; i < warmRuns; i++)
                {
                    watch.Restart();
                    _ = await SymbolFinder.FindReferencesAsync(symbol, solution, cancellationToken);
                    runs.Add(watch.Elapsed.TotalMilliseconds);
                }

                warm += runs.Count > 0 ? Kea.Tooling.Stats.Median(runs) : 0;
            }

            metrics["find_usages_cold_ms"] = cold;
            metrics["find_usages_warm_ms"] = warm;
            info["references"] = references;
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        metrics["managed_mb"] = GC.GetTotalMemory(forceFullCollection: true) / 1024d / 1024d;
        using (var process = Process.GetCurrentProcess())
        {
            process.Refresh();
            metrics["peak_working_set_mb"] = process.PeakWorkingSet64 / 1024d / 1024d;
        }

        GC.KeepAlive(compilations);
        GC.KeepAlive(solution);
        return new Sample(metrics, info, errors);
    }
}
