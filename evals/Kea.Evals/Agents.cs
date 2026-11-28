using System.Text.Json;
using Kea.Tooling;

namespace Kea.Evals;

/// <summary>What 1 agent run cost and said.</summary>
public sealed record AgentRun(
    string? Reply,
    bool IsError,
    double DurationMs,
    int Turns,
    long InputTokens,
    long OutputTokens,
    long CacheReadTokens,
    long CacheWriteTokens,
    double CostUsd,
    string? Error);

public interface IAgent
{
    string Name { get; }

    /// <summary>The command line the agent runs, for a dry run.</summary>
    IReadOnlyList<string> CommandLine(string prompt, string repository, string tools, string workDirectory);

    Task<AgentRun> RunAsync(string prompt, string repository, string tools, string workDirectory, TextWriter log, CancellationToken cancellationToken);
}

/// <summary>Claude Code in print mode (<c>claude -p</c>) with JSON output.
/// Tool sets: <c>files</c> (built-in file tools only), <c>passenger</c> (Passenger's MCP server, from the
/// KEA_PASSENGER_PATH variable) and <c>kea</c> (from phase 1).</summary>
public sealed class ClaudeCodeAgent : IAgent
{
    private const string FileTools = "Read,Grep,Glob,Edit,Write,Bash(dotnet:*),Bash(git:*)";

    public string Name => "claude-code";

    public IReadOnlyList<string> CommandLine(string prompt, string repository, string tools, string workDirectory)
    {
        var mcpConfig = WriteMcpConfig(repository, tools, workDirectory);
        var allowed = tools switch
        {
            "files" => FileTools,
            "passenger" => $"{FileTools},mcp__passenger",
            _ => throw new ArgumentException($"The tool set '{tools}' is not known. Use files or passenger. Kea's own comes in phase 1."),
        };
        return
        [
            Executable,
            "-p", prompt,
            "--output-format", "json",
            "--permission-mode", "acceptEdits",
            "--strict-mcp-config",
            "--mcp-config", mcpConfig,
            "--allowedTools", allowed,
        ];
    }

    public async Task<AgentRun> RunAsync(string prompt, string repository, string tools, string workDirectory, TextWriter log, CancellationToken cancellationToken)
    {
        var command = CommandLine(prompt, repository, tools, workDirectory);
        var result = await Processes.ExecAsync(command[0], command.Skip(1), repository, null, log, cancellationToken);
        return Parse(result.StandardOutput, result.ExitCode);
    }

    /// <summary>Reads the JSON result object that <c>claude -p --output-format json</c> prints.</summary>
    public static AgentRun Parse(string output, int exitCode)
    {
        try
        {
            using var document = JsonDocument.Parse(output);
            var root = document.RootElement;
            var usage = root.TryGetProperty("usage", out var u) ? u : default;
            return new AgentRun(
                String(root, "result"),
                exitCode != 0 || (root.TryGetProperty("is_error", out var e) && e.ValueKind == JsonValueKind.True),
                Number(root, "duration_ms"),
                (int)Number(root, "num_turns"),
                (long)Number(usage, "input_tokens"),
                (long)Number(usage, "output_tokens"),
                (long)Number(usage, "cache_read_input_tokens"),
                (long)Number(usage, "cache_creation_input_tokens"),
                Number(root, "total_cost_usd"),
                exitCode != 0 ? $"claude exited with code {exitCode}." : null);
        }
        catch (JsonException)
        {
            return new AgentRun(null, true, 0, 0, 0, 0, 0, 0, 0, $"claude exited with code {exitCode} and wrote no JSON result.");
        }
    }

    private static string Executable =>
        Environment.GetEnvironmentVariable("KEA_CLAUDE_PATH") ?? (OperatingSystem.IsWindows() ? "claude.cmd" : "claude");

    private static string WriteMcpConfig(string repository, string tools, string workDirectory)
    {
        object servers = tools switch
        {
            "passenger" => new Dictionary<string, object>
            {
                ["passenger"] = new
                {
                    command = Environment.GetEnvironmentVariable("KEA_PASSENGER_PATH")
                        ?? throw new InvalidOperationException("Set KEA_PASSENGER_PATH to Passenger's executable for the passenger tool set."),
                    args = new[] { "--mcp", repository },
                },
            },
            _ => new Dictionary<string, object>(),
        };
        var path = Path.Combine(workDirectory, "mcp.json");
        Json.Write(path, new { mcpServers = servers });
        return path;
    }

    private static string? String(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static double Number(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : 0;
}
