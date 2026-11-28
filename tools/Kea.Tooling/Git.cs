using System.Text.RegularExpressions;

namespace Kea.Tooling;

public static partial class Git
{
    /// <summary>A full 40-character commit SHA.</summary>
    [GeneratedRegex("^[0-9a-f]{40}$")]
    public static partial Regex CommitSha();

    /// <summary>Puts <paramref name="directory"/> at <paramref name="commit"/> of <paramref name="repository"/>,
    /// with a shallow fetch of that commit only. A directory that is already at the commit is left as it is.</summary>
    public static async Task CheckoutAsync(
        string repository,
        string commit,
        string directory,
        TextWriter? log,
        CancellationToken cancellationToken)
    {
        if (Directory.Exists(Path.Combine(directory, ".git")))
        {
            var head = await Processes.ExecAsync("git", ["rev-parse", "HEAD"], directory, null, null, cancellationToken);
            if (head.ExitCode == 0 && head.StandardOutput.Trim() == commit)
            {
                log?.WriteLine($"{directory} is already at {commit}.");
                return;
            }
        }
        else
        {
            Directory.CreateDirectory(directory);
            await Processes.RunAsync("git", ["init", "--quiet"], directory, log, cancellationToken);
            await Processes.RunAsync("git", ["remote", "add", "origin", repository], directory, log, cancellationToken);
        }

        log?.WriteLine($"Fetching {repository} at {commit}.");
        await Processes.RunAsync("git", ["fetch", "--depth", "1", "--quiet", "origin", commit], directory, log, cancellationToken);
        await Processes.RunAsync("git", ["checkout", "--quiet", "--force", "FETCH_HEAD"], directory, log, cancellationToken);
    }
}
