using Kea.Evals;
using Kea.Tooling;

namespace Kea.Evals.Tests;

public class TaskSetTests
{
    [Fact]
    public void The_committed_tasks_are_valid()
    {
        var (tasks, errors) = TaskSet.Load(Path.Combine(Kea.Benchmarks.Tests.TestPaths.RepositoryRoot, "evals", "tasks"));

        Assert.Empty(errors);
        Assert.NotEmpty(tasks);
    }

    [Fact]
    public void Load_reports_each_problem()
    {
        var directory = Directory.CreateTempSubdirectory("kea-tasks-");
        try
        {
            Write(directory.FullName, "good", Task("good"));
            Write(directory.FullName, "other-folder", Task("not-the-folder"));
            Write(directory.FullName, "bad-commit", Task("bad-commit") with { Commit = "main" });
            Write(directory.FullName, "no-expected", Task("no-expected") with { Check = new EvalCheck("answer") });
            Write(directory.FullName, "missing-file", Task("missing-file") with { Check = new EvalCheck("command", Command: "dotnet test", Files: ["hidden/Test.cs"]) });
            Directory.CreateDirectory(Path.Combine(directory.FullName, "empty"));

            var (tasks, errors) = TaskSet.Load(directory.FullName);

            Assert.Equal(new[] { "good" }, tasks.Select(t => t.Task.Id));
            Assert.Contains(errors, e => e.Contains("same as its folder name", StringComparison.Ordinal));
            Assert.Contains(errors, e => e.Contains("40-character SHA", StringComparison.Ordinal));
            Assert.Contains(errors, e => e.Contains("at least 1 expected item", StringComparison.Ordinal));
            Assert.Contains(errors, e => e.Contains("'hidden/Test.cs' does not exist", StringComparison.Ordinal));
            Assert.Contains(errors, e => e.Contains("empty: task.json is missing", StringComparison.Ordinal));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void An_answer_task_adds_the_answer_format_to_the_prompt() =>
        Assert.EndsWith(EvalTask.AnswerFormat, Task("t").FullPrompt, StringComparison.Ordinal);

    private static EvalTask Task(string id) => new(
        id,
        "Title",
        "query",
        "https://github.com/example/repo",
        new string('a', 40),
        "App.slnx",
        "List the things.",
        new EvalCheck("answer", Expected: ["A"]));

    private static void Write(string root, string folder, EvalTask task) =>
        Json.Write(Path.Combine(root, folder, "task.json"), task);
}
