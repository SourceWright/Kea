using System.Globalization;
using System.Text.Json;
using Kea.Evals;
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
        "validate" => Validate(cli),
        "run" => await RunAsync(cli, cancel.Token),
        _ => Usage(),
    };
}
catch (Exception e) when (e is ArgumentException or InvalidDataException or InvalidOperationException or IOException or JsonException)
{
    Console.Error.WriteLine($"error: {e.Message}");
    return 2;
}

static string TasksDirectory(CommandLine cli, string root) => cli.Get("tasks") ?? Path.Combine(root, "evals", "tasks");

static int Validate(CommandLine cli)
{
    var root = RepositoryRoot.Find(cli.Get("root"));
    var (tasks, errors) = TaskSet.Load(TasksDirectory(cli, root));
    foreach (var error in errors)
    {
        Console.Error.WriteLine($"error: {error}");
    }

    var byCategory = string.Join(", ", tasks.GroupBy(t => t.Task.Category).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} {g.Count()}"));
    Console.WriteLine($"{tasks.Count} valid tasks ({(byCategory.Length > 0 ? byCategory : "none")}), {errors.Count} errors.");
    return errors.Count == 0 ? 0 : 1;
}

static async Task<int> RunAsync(CommandLine cli, CancellationToken cancellationToken)
{
    var root = RepositoryRoot.Find(cli.Get("root"));
    var (tasks, errors) = TaskSet.Load(TasksDirectory(cli, root));
    if (errors.Count > 0)
    {
        throw new InvalidDataException($"The tasks are not valid. Run the validate command. First error: {errors[0]}");
    }

    var selected = cli.GetAll("only") is { Count: > 0 } only ? tasks.Where(t => only.Contains(t.Task.Id)).ToList() : tasks.ToList();
    if (selected.Count == 0)
    {
        throw new ArgumentException("No task matches --only.");
    }

    IAgent agent = (cli.Get("agent") ?? "claude-code") switch
    {
        "claude-code" => new ClaudeCodeAgent(),
        var other => throw new ArgumentException($"The agent '{other}' is not known. Use claude-code."),
    };
    var tools = cli.Get("tools") ?? "files";
    var result = await EvalRunner.RunAsync(
        selected,
        agent,
        tools,
        Path.Combine(root, "artifacts", "evals"),
        cli.Has("dry-run"),
        Console.Error,
        cancellationToken);

    var output = cli.Get("out") ?? Path.Combine(root, "artifacts", "evals", $"{agent.Name}-{tools}.evals.json");
    Json.Write(output, result);
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"{result.Passed} of {result.Tasks.Count} passed, {result.TotalTokens} tokens, {result.TotalCostUsd:F2} USD. Wrote {output}."));
    return 0;
}

static int Usage()
{
    Console.Error.WriteLine("""
        Kea evals

          validate [--tasks DIR] [--root DIR]
                   Check every evals/tasks/*/task.json. Exit code 1 means errors.
          run      [--agent claude-code] [--tools files|passenger] [--only ID ...] [--dry-run] [--out FILE]
                   Check out each task's repository, run the agent, then run the task's check.
                   --dry-run checks out the repositories and prints the agent command only.
        """);
    return 2;
}
