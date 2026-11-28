using System.Diagnostics;
using System.Text;

namespace Kea.Tooling;

public sealed record ProcessResult(int ExitCode, string StandardOutput);

/// <summary>Starts processes with an argument list (no shell quoting) and streams their output.</summary>
public static class Processes
{
    /// <summary>Runs a process. Its standard output is returned. Each line of standard output goes to
    /// <paramref name="output"/> and each line of standard error goes to <paramref name="errors"/>, when given.
    /// Cancellation kills the whole process tree.</summary>
    public static async Task<ProcessResult> ExecAsync(
        string file,
        IEnumerable<string> arguments,
        string workingDirectory,
        TextWriter? output,
        TextWriter? errors,
        CancellationToken cancellationToken)
    {
        var info = new ProcessStartInfo(file)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException($"Cannot start {file}.");
        var stdout = new StringBuilder();
        var outTask = PumpAsync(process.StandardOutput, line =>
        {
            stdout.AppendLine(line);
            output?.WriteLine(line);
        });
        var errTask = PumpAsync(process.StandardError, line => errors?.WriteLine(line));
        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        await Task.WhenAll(outTask, errTask);
        return new ProcessResult(process.ExitCode, stdout.ToString());
    }

    /// <summary>Runs a process and throws when its exit code is not 0.</summary>
    public static async Task<string> RunAsync(
        string file,
        IEnumerable<string> arguments,
        string workingDirectory,
        TextWriter? log,
        CancellationToken cancellationToken)
    {
        var list = arguments.ToList();
        var result = await ExecAsync(file, list, workingDirectory, log, log, cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"'{file} {string.Join(' ', list)}' exited with code {result.ExitCode} in {workingDirectory}.");
        }

        return result.StandardOutput;
    }

    /// <summary>Runs a command line through the system shell: <c>cmd /c</c> on Windows, <c>bash -c</c> elsewhere.</summary>
    public static Task<ProcessResult> ShellAsync(
        string commandLine,
        string workingDirectory,
        TextWriter? log,
        CancellationToken cancellationToken) =>
        OperatingSystem.IsWindows()
            ? ExecAsync("cmd.exe", ["/c", commandLine], workingDirectory, log, log, cancellationToken)
            : ExecAsync("/bin/bash", ["-c", commandLine], workingDirectory, log, log, cancellationToken);

    private static async Task PumpAsync(StreamReader reader, Action<string> onLine)
    {
        while (await reader.ReadLineAsync() is { } line)
        {
            onLine(line);
        }
    }
}
