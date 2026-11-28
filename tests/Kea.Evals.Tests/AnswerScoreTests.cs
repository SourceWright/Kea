using Kea.Evals;

namespace Kea.Evals.Tests;

public class AnswerScoreTests
{
    private static readonly string[] Expected = ["A", "B"];

    [Fact]
    public void An_exact_set_passes_in_any_order()
    {
        var score = AnswerScore.Score("I checked the code.\n\n[\"B\", \"A\"]", Expected);

        Assert.True(score.Passed);
        Assert.Equal(1, score.Precision);
        Assert.Equal(1, score.Recall);
    }

    [Fact]
    public void The_last_array_counts_and_earlier_arrays_are_ignored()
    {
        var score = AnswerScore.Score("First guess: [\"A\"]. Final:\n[\"A\", \"B\"]", Expected);

        Assert.True(score.Passed);
    }

    [Fact]
    public void A_missing_and_an_extra_item_fail_with_precision_and_recall()
    {
        var score = AnswerScore.Score("[\"A\", \"C\"]", Expected);

        Assert.False(score.Passed);
        Assert.Equal(new[] { "B" }, score.Missing);
        Assert.Equal(new[] { "C" }, score.Extra);
        Assert.Equal(0.5, score.Precision);
        Assert.Equal(0.5, score.Recall);
    }

    [Theory]
    [InlineData("No list here.")]
    [InlineData("[1, 2]")]
    [InlineData(null)]
    public void A_reply_without_a_string_array_fails(string? reply)
    {
        var score = AnswerScore.Score(reply, Expected);

        Assert.False(score.Passed);
        Assert.NotNull(score.Error);
    }

    [Fact]
    public void Brackets_inside_strings_do_not_break_the_parse()
    {
        Assert.Equal(new[] { "List<int>[]", "B" }, AnswerScore.LastStringArray("x [\"List<int>[]\", \"B\"]"));
    }
}
