using System.Text.Json;
using Kea.Benchmarks;
using Kea.Tooling;

using var cancel = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancel.Cancel();
};

try
{
    var cli = CommandLine.Parse(args);
    return cli.Command switch
    {
        "prepare" => await PrepareAsync(cli, cancel.Token),
        "run" => await RunAsync(cli, cancel.Token),
        "measure" => await MeasureAsync(cli, cancel.Token),
        "compare" => Compare(cli),
        "list" => List(cli),
        _ => Usage(),
    };
}
catch (Exception e) when (e is ArgumentException or InvalidDataException or InvalidOperationException or IOException or JsonException)
{
    Console.Error.WriteLine($"error: {e.Message}");
    return 2;
}

static (string Root, IReadOnlyList<CorpusEntry> Entries) Select(CommandLine cli)
{
    var root = RepositoryRoot.Find(cli.Get("root"));
    var corpus = Corpus.Load(cli.Get("corpus") ?? Path.Combine(root, "bench", "corpus.json"));
    return (root, corpus.Select(cli.Get("tier") ?? "pr", cli.Get("only")));
}

static async Task<int> PrepareAsync(CommandLine cli, CancellationToken cancellationToken)
{
    var (root, entries) = Select(cli);
    await Runner.PrepareAsync(root, entries, Console.Error, cancellationToken);
    return 0;
}

static async Task<int> RunAsync(CommandLine cli, CancellationToken cancellationToken)
{
    var (root, entries) = Select(cli);
    var result = await Runner.RunAsync(
        root,
        entries,
        cli.GetInt("iterations", 5),
        cli.GetInt("warm-runs", 5),
        Console.Error,
        cancellationToken);
    var output = cli.Get("out") ?? Path.Combine(root, "artifacts", "bench", "run.bench.json");
    Json.Write(output, result);
    Console.Error.WriteLine($"Wrote {output}.");
    foreach (var entry in result.Entries)
    {
        var line = string.Join(", ", entry.Metrics.Select(m => $"{m.Key} {m.Value.Median:F1}"));
        Console.WriteLine($"{entry.Name}: {line}");
    }

    return 0;
}

static async Task<int> MeasureAsync(CommandLine cli, CancellationToken cancellationToken)
{
    var sample = await Measure.RunAsync(
        cli.Require("solution"),
        cli.GetAll("symbol"),
        cli.GetInt("warm-runs", 5),
        Console.Error,
        cancellationToken);
    Console.WriteLine(Measure.Marker + JsonSerializer.Serialize(sample, Json.Compact));
    return 0;
}

static int Compare(CommandLine cli)
{
    var comparison = Comparison.Create(
        Json.Read<RunResult>(cli.Require("base")),
        Json.Read<RunResult>(cli.Require("head")),
        cli.GetDouble("threshold", 0.10));
    var markdown = comparison.ToMarkdown();
    Console.WriteLine(markdown);
    if (cli.Get("summary") is { } summary)
    {
        File.AppendAllText(summary, markdown);
    }

    return comparison.HasRegression ? 1 : 0;
}

static int List(CommandLine cli)
{
    foreach (var entry in Select(cli).Entries)
    {
        Console.WriteLine(entry.Name);
    }

    return 0;
}

static int Usage()
{
    Console.Error.WriteLine("""
        Kea benchmarks

          list     [--tier pr|nightly|all] [--corpus FILE] [--root DIR]
                   Print the names of the entries, 1 for each line.
          prepare  [--tier pr|nightly|all] [--only NAME] [--corpus FILE] [--root DIR]
                   Check out the corpus repositories at their commits and restore them.
          run      [--tier ...] [--only NAME] [--iterations 5] [--warm-runs 5] [--out FILE]
                   Measure each entry in its own process, iterations times.
          compare  --base FILE --head FILE [--threshold 0.10] [--summary FILE]
                   Compare 2 runs. Exit code 1 means a regression.
          measure  --solution FILE [--symbol ID ...] [--warm-runs 5]
                   Measure 1 solution once. The run command starts this.
        """);
    return 2;
}
