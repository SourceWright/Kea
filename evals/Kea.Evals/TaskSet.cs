using System.Text.Json;
using Kea.Tooling;

namespace Kea.Evals;

public sealed record LoadedTask(EvalTask Task, string Directory);

public static class TaskSet
{
    /// <summary>Loads every <c>task.json</c> under <paramref name="tasksDirectory"/>. The errors list is empty when all are valid.</summary>
    public static (IReadOnlyList<LoadedTask> Tasks, IReadOnlyList<string> Errors) Load(string tasksDirectory)
    {
        var tasks = new List<LoadedTask>();
        var errors = new List<string>();
        if (!System.IO.Directory.Exists(tasksDirectory))
        {
            errors.Add($"The folder {tasksDirectory} does not exist.");
            return (tasks, errors);
        }

        foreach (var directory in System.IO.Directory.GetDirectories(tasksDirectory).Order(StringComparer.Ordinal))
        {
            var folderName = Path.GetFileName(directory);
            var file = Path.Combine(directory, "task.json");
            if (!File.Exists(file))
            {
                errors.Add($"{folderName}: task.json is missing.");
                continue;
            }

            EvalTask task;
            try
            {
                task = Json.Read<EvalTask>(file);
            }
            catch (JsonException e)
            {
                errors.Add($"{folderName}: task.json is not valid JSON: {e.Message}");
                continue;
            }

            var taskErrors = task.Validate(folderName, directory).ToList();
            errors.AddRange(taskErrors);
            if (taskErrors.Count == 0)
            {
                tasks.Add(new LoadedTask(task, directory));
            }
        }

        return (tasks, errors);
    }
}
