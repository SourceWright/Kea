using Kea.Evals;

namespace Kea.Evals.Tests;

public class ClaudeCodeAgentTests
{
    [Fact]
    public void Parse_reads_the_reply_usage_and_cost()
    {
        const string output = """
            {"type":"result","subtype":"success","is_error":false,"duration_ms":41250,"num_turns":7,
             "result":"Done.\n[\"A\"]","total_cost_usd":0.1234,
             "usage":{"input_tokens":1200,"output_tokens":800,"cache_read_input_tokens":30000,"cache_creation_input_tokens":5000}}
            """;

        var run = ClaudeCodeAgent.Parse(output, exitCode: 0);

        Assert.False(run.IsError);
        Assert.Equal("Done.\n[\"A\"]", run.Reply);
        Assert.Equal(7, run.Turns);
        Assert.Equal(41250, run.DurationMs);
        Assert.Equal(1200, run.InputTokens);
        Assert.Equal(800, run.OutputTokens);
        Assert.Equal(30000, run.CacheReadTokens);
        Assert.Equal(5000, run.CacheWriteTokens);
        Assert.Equal(0.1234, run.CostUsd);
    }

    [Fact]
    public void Parse_marks_a_failed_or_unreadable_run_as_an_error()
    {
        Assert.True(ClaudeCodeAgent.Parse("not json", exitCode: 1).IsError);
        Assert.True(ClaudeCodeAgent.Parse("""{"is_error":true,"result":"x"}""", exitCode: 0).IsError);
    }

    [Fact]
    public void CommandLine_uses_print_mode_json_output_and_a_strict_mcp_config()
    {
        var work = Directory.CreateTempSubdirectory("kea-agent-");
        try
        {
            var command = new ClaudeCodeAgent().CommandLine("Find X.", "repo", "files", work.FullName);

            Assert.Equal("-p", command[1]);
            Assert.Equal("Find X.", command[2]);
            Assert.Contains("--strict-mcp-config", command);
            Assert.Equal("json", command[command.ToList().IndexOf("--output-format") + 1]);
            Assert.True(File.Exists(Path.Combine(work.FullName, "mcp.json")));
            Assert.Throws<ArgumentException>(() => new ClaudeCodeAgent().CommandLine("Find X.", "repo", "kea", work.FullName));
        }
        finally
        {
            work.Delete(recursive: true);
        }
    }
}
