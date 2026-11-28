using Kea.Benchmarks;

namespace Kea.Benchmarks.Tests;

public class CorpusTests
{
    [Fact]
    public void The_committed_corpus_is_valid()
    {
        var corpus = Corpus.Load(Path.Combine(TestPaths.RepositoryRoot, "bench", "corpus.json"));

        Assert.Contains(corpus.Entries, e => e is { Name: "kea", IsSelf: true, Tier: "pr" });
        Assert.All(corpus.Entries.Where(e => !e.IsSelf), e => Assert.Matches("^[0-9a-f]{40}$", e.Commit));
    }

    [Fact]
    public void Validate_reports_each_problem()
    {
        var corpus = new Corpus(
        [
            new CorpusEntry("Bad Name", "weekly", "app.txt"),
            new CorpusEntry("remote", "pr", "a.sln", Repository: "https://example.com/a", Commit: "main"),
            new CorpusEntry("self", "pr", "a.sln", Commit: new string('a', 40), Symbols: ["Namespace.Type"]),
            new CorpusEntry("self", "pr", "a.sln"),
        ]);

        var errors = corpus.Validate();

        Assert.Contains(errors, e => e.Contains("'Bad Name'", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("tier must be pr or nightly", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("must end with .sln", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("40-character commit SHA", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("a commit needs a repository", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("not a documentation ID", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("'self' is used 2 times", StringComparison.Ordinal));
    }

    [Fact]
    public void Select_filters_by_tier_and_name()
    {
        var corpus = new Corpus([new CorpusEntry("a", "pr", "a.sln"), new CorpusEntry("b", "nightly", "b.sln")]);

        Assert.Equal(new[] { "a" }, corpus.Select("pr", null).Select(e => e.Name));
        Assert.Equal(new[] { "a", "b" }, corpus.Select("all", null).Select(e => e.Name));
        Assert.Equal(new[] { "b" }, corpus.Select("all", "b").Select(e => e.Name));
        Assert.Throws<ArgumentException>(() => corpus.Select("weekly", null));
        Assert.Throws<ArgumentException>(() => corpus.Select("pr", "b"));
    }
}
