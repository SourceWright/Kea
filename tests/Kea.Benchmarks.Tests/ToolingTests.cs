using Kea.Tooling;

namespace Kea.Benchmarks.Tests;

public class ToolingTests
{
    [Fact]
    public void CommandLine_reads_the_command_repeated_options_and_flags()
    {
        var cli = CommandLine.Parse(["run", "--symbol", "T:A", "--symbol", "T:B", "--dry-run", "--iterations", "3"]);

        Assert.Equal("run", cli.Command);
        Assert.Equal(new[] { "T:A", "T:B" }, cli.GetAll("symbol"));
        Assert.True(cli.Has("dry-run"));
        Assert.Equal(3, cli.GetInt("iterations", 5));
        Assert.Equal(5, cli.GetInt("warm-runs", 5));
        Assert.Throws<ArgumentException>(() => cli.Require("out"));
    }

    [Fact]
    public void CommandLine_rejects_a_second_command() =>
        Assert.Throws<ArgumentException>(() => CommandLine.Parse(["run", "compare"]));

    [Theory]
    [InlineData(new[] { 3.0, 1.0, 2.0 }, 2.0)]
    [InlineData(new[] { 4.0, 1.0, 3.0, 2.0 }, 2.5)]
    [InlineData(new[] { 7.0 }, 7.0)]
    public void Median_of_odd_and_even_counts(double[] values, double expected) =>
        Assert.Equal(expected, Stats.Median(values));
}
