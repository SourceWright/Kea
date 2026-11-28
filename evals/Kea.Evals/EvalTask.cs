using System.Text.RegularExpressions;
using Kea.Tooling;

namespace Kea.Evals;

/// <summary>1 eval task, stored as <c>evals/tasks/{Id}/task.json</c>. See docs/evals.md.</summary>
/// <param name="Prompt">The text the agent gets. For an answer check, the runner adds the answer format.</param>
public sealed partial record EvalTask(
    string Id,
    string Title,
    string Category,
    string Repository,
    string Commit,
    string Solution,
    string Prompt,
    EvalCheck Check,
    int TimeoutMinutes = 30,
    IReadOnlyList<string>? Tags = null)
{
    public static readonly IReadOnlyList<string> Categories =
        ["query", "bugfix", "feature", "refactor", "performance", "production-error", "weak-tests"];

    public const string AnswerFormat =
        "When you are done, end your reply with a JSON array of strings that lists exactly the items asked for, " +
        "and write nothing after the array.";

    /// <summary>The prompt the agent gets.</summary>
    public string FullPrompt => Check.Kind == EvalCheck.AnswerKind ? $"{Prompt}\n\n{AnswerFormat}" : Prompt;

    public IEnumerable<string> Validate(string folderName, string taskDirectory)
    {
        if (!IdPattern().IsMatch(Id ?? ""))
        {
            yield return $"The id '{Id}' must use only lowercase letters, digits and hyphens.";
        }

        if (Id != folderName)
        {
            yield return $"{Id}: the id must be the same as its folder name '{folderName}'.";
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            yield return $"{Id}: the title is empty.";
        }

        if (!Categories.Contains(Category))
        {
            yield return $"{Id}: the category must be one of {string.Join(", ", Categories)}, not '{Category}'.";
        }

        if (Repository is null || !Repository.StartsWith("https://", StringComparison.Ordinal))
        {
            yield return $"{Id}: the repository must be an https URL.";
        }

        if (Commit is null || !Git.CommitSha().IsMatch(Commit))
        {
            yield return $"{Id}: the commit must be a full 40-character SHA.";
        }

        if (string.IsNullOrWhiteSpace(Solution))
        {
            yield return $"{Id}: the solution is empty.";
        }

        if (string.IsNullOrWhiteSpace(Prompt))
        {
            yield return $"{Id}: the prompt is empty.";
        }

        if (TimeoutMinutes is < 1 or > 240)
        {
            yield return $"{Id}: the timeout must be from 1 to 240 minutes.";
        }

        if (Check is null)
        {
            yield return $"{Id}: the check is missing.";
            yield break;
        }

        foreach (var error in Check.Validate(Id ?? "", taskDirectory))
        {
            yield return error;
        }
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex IdPattern();
}

/// <summary>How the runner decides if the agent passed.</summary>
/// <param name="Kind"><c>answer</c>: the reply must end with a JSON array that has exactly <paramref name="Expected"/>.
/// <c>command</c>: after the agent stops, the runner copies <paramref name="Files"/> into the repository and runs
/// <paramref name="Command"/>; exit code 0 is a pass.</param>
/// <param name="Files">Files of the task folder, for example hidden tests, copied to the same relative path in the repository.</param>
public sealed record EvalCheck(
    string Kind,
    IReadOnlyList<string>? Expected = null,
    string? Command = null,
    IReadOnlyList<string>? Files = null)
{
    public const string AnswerKind = "answer";
    public const string CommandKind = "command";

    public IEnumerable<string> Validate(string id, string taskDirectory)
    {
        switch (Kind)
        {
            case AnswerKind:
                if (Expected is not { Count: > 0 })
                {
                    yield return $"{id}: an answer check needs at least 1 expected item.";
                }
                else if (Expected.Distinct(StringComparer.Ordinal).Count() != Expected.Count)
                {
                    yield return $"{id}: the expected items have duplicates.";
                }

                break;
            case CommandKind:
                if (string.IsNullOrWhiteSpace(Command))
                {
                    yield return $"{id}: a command check needs a command.";
                }

                foreach (var file in Files ?? [])
                {
                    if (Path.IsPathRooted(file) || file.Contains("..", StringComparison.Ordinal))
                    {
                        yield return $"{id}: the check file '{file}' must be a relative path inside the task folder.";
                    }
                    else if (!File.Exists(Path.Combine(taskDirectory, file)))
                    {
                        yield return $"{id}: the check file '{file}' does not exist.";
                    }
                }

                break;
            default:
                yield return $"{id}: the check kind must be answer or command, not '{Kind}'.";
                break;
        }
    }
}
