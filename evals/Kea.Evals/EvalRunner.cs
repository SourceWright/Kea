using Kea.Tooling;

namespace Kea.Evals;

public sealed record TaskResult(
    string Id,
    string Category,
    bool Passed,
    AgentRun? Agent,
    AnswerScore? Answer,
    int? CheckExitCode,
    string? Error);

public sealed record EvalRunResult(
    string Agent,
    string Tools,
    DateTimeOffset Started,
    IReadOnlyList<TaskResult> Tasks)
{
    public int Passed => Tasks.Count(t => t.Passed);
    public long TotalTokens => Tasks.Sum(t => t.Agent is { } a ? a.InputTokens + a.OutputTokens + a.CacheReadTokens + a.CacheWriteTokens : 0);
    public double TotalCostUsd => Tasks.Sum(t => t.Agent?.CostUsd ?? 0);
}

public static class EvalRunner
{
    public static async Task<EvalRunResult> RunAsync(
        IReadOnlyList<LoadedTask> tasks,
        IAgent agent,
        string tools,
        string workRoot,
        bool dryRun,
        TextWriter log,
        CancellationToken cancellationToken)
    {
        var started = DateTimeOffset.UtcNow;
        var runDirectory = Path.Combine(workRoot, started.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture));
        var results = new List<TaskResult>();
        foreach (var (task, taskDirectory) in tasks)
        {
            log.WriteLine($"[{task.Id}] {task.Title}");
            var work = Path.Combine(runDirectory, task.Id);
            var repository = Path.Combine(work, "repo");
            try
            {
                await Git.CheckoutAsync(task.Repository, task.Commit, repository, log, cancellationToken);
                if (dryRun)
                {
                    log.WriteLine(string.Join(' ', agent.CommandLine(task.FullPrompt, repository, tools, work).Select(Quote)));
                    results.Add(new TaskResult(task.Id, task.Category, false, null, null, null, "Dry run: the agent did not run."));
                    continue;
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromMinutes(task.TimeoutMinutes));
                AgentRun run;
                try
                {
                    run = await agent.RunAsync(task.FullPrompt, repository, tools, work, log, timeout.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    results.Add(new TaskResult(task.Id, task.Category, false, null, null, null, $"Timed out after {task.TimeoutMinutes} minutes."));
                    continue;
                }

                results.Add(await CheckAsync(task, taskDirectory, repository, run, log, cancellationToken));
            }
            catch (InvalidOperationException e)
            {
                results.Add(new TaskResult(task.Id, task.Category, false, null, null, null, e.Message));
            }

            log.WriteLine($"[{task.Id}] {(results[^1].Passed ? "passed" : "failed")}");
        }

        return new EvalRunResult(agent.Name, tools, started, results);
    }

    private static async Task<TaskResult> CheckAsync(EvalTask task, string taskDirectory, string repository, AgentRun run, TextWriter log, CancellationToken cancellationToken)
    {
        if (task.Check.Kind == EvalCheck.AnswerKind)
        {
            var score = AnswerScore.Score(run.Reply, task.Check.Expected!);
            return new TaskResult(task.Id, task.Category, score.Passed && !run.IsError, run, score, null, run.Error ?? score.Error);
        }

        foreach (var file in task.Check.Files ?? [])
        {
            var target = Path.Combine(repository, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(taskDirectory, file), target, overwrite: true);
        }

        var check = await Processes.ShellAsync(task.Check.Command!, repository, log, cancellationToken);
        return new TaskResult(task.Id, task.Category, check.ExitCode == 0 && !run.IsError, run, null, check.ExitCode, run.Error);
    }

    private static string Quote(string argument) => argument.Contains(' ', StringComparison.Ordinal) ? $"\"{argument}\"" : argument;
}
