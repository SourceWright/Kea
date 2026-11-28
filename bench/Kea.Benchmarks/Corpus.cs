using System.Text.RegularExpressions;
using Kea.Tooling;

namespace Kea.Benchmarks;

/// <summary>The solutions the benchmarks open. See docs/benchmarks.md.</summary>
public sealed record Corpus(IReadOnlyList<CorpusEntry> Entries)
{
    public static readonly IReadOnlyList<string> Tiers = ["pr", "nightly"];

    public static Corpus Load(string path)
    {
        var corpus = Json.Read<Corpus>(path);
        var errors = corpus.Validate();
        if (errors.Count > 0)
        {
            throw new InvalidDataException(
                $"{path} is not valid:{Environment.NewLine}- {string.Join(Environment.NewLine + "- ", errors)}");
        }

        return corpus;
    }

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (Entries is not { Count: > 0 })
        {
            errors.Add("The corpus has no entries.");
            return errors;
        }

        foreach (var duplicate in Entries.GroupBy(e => e.Name).Where(g => g.Count() > 1))
        {
            errors.Add($"The name '{duplicate.Key}' is used {duplicate.Count()} times.");
        }

        foreach (var entry in Entries)
        {
            errors.AddRange(entry.Validate());
        }

        return errors;
    }

    /// <summary>The entries of <paramref name="tier"/> ("pr", "nightly" or "all"), or the one named <paramref name="only"/>.</summary>
    public IReadOnlyList<CorpusEntry> Select(string tier, string? only)
    {
        if (tier != "all" && !Tiers.Contains(tier))
        {
            throw new ArgumentException($"--tier must be pr, nightly or all, not '{tier}'.");
        }

        var selected = Entries
            .Where(e => (tier == "all" || e.Tier == tier) && (only is null || e.Name == only))
            .ToList();
        return selected.Count > 0
            ? selected
            : throw new ArgumentException($"No corpus entry matches tier '{tier}'{(only is null ? "" : $" and name '{only}'")}.");
    }
}

/// <param name="Name">A short id: lowercase letters, digits and hyphens.</param>
/// <param name="Tier">"pr" runs on each pull request; "nightly" runs each night.</param>
/// <param name="Solution">The solution or project to open, relative to the entry's root.</param>
/// <param name="Repository">A Git repository URL. Null means this repository.</param>
/// <param name="Commit">The full commit SHA to check out. Required with <paramref name="Repository"/>.</param>
/// <param name="Symbols">Documentation IDs to find usages of, for example <c>T:Namespace.Type</c>.</param>
/// <param name="Notes">Free text, for example which SDK the entry needs.</param>
public sealed partial record CorpusEntry(
    string Name,
    string Tier,
    string Solution,
    string? Repository = null,
    string? Commit = null,
    IReadOnlyList<string>? Symbols = null,
    string? Notes = null)
{
    private static readonly string[] SolutionExtensions = [".sln", ".slnx", ".slnf", ".csproj"];
    private static readonly string[] SymbolPrefixes = ["T:", "M:", "P:", "F:", "E:", "N:"];

    public bool IsSelf => Repository is null;

    /// <summary>This repository for a self entry, else <c>artifacts/corpus/{Name}</c>.</summary>
    public string RootIn(string repositoryRoot) =>
        IsSelf ? repositoryRoot : Path.Combine(repositoryRoot, "artifacts", "corpus", Name);

    public string SolutionIn(string repositoryRoot) => Path.GetFullPath(Path.Combine(RootIn(repositoryRoot), Solution));

    public IEnumerable<string> Validate()
    {
        if (!NamePattern().IsMatch(Name ?? ""))
        {
            yield return $"The name '{Name}' must use only lowercase letters, digits and hyphens.";
        }

        if (!Corpus.Tiers.Contains(Tier))
        {
            yield return $"{Name}: the tier must be pr or nightly, not '{Tier}'.";
        }

        if (string.IsNullOrWhiteSpace(Solution) || !SolutionExtensions.Any(e => Solution.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
        {
            yield return $"{Name}: the solution must end with .sln, .slnx, .slnf or .csproj.";
        }

        if (Repository is not null)
        {
            if (!Repository.StartsWith("https://", StringComparison.Ordinal))
            {
                yield return $"{Name}: the repository must be an https URL.";
            }

            if (Commit is null || !Git.CommitSha().IsMatch(Commit))
            {
                yield return $"{Name}: a repository entry needs a full 40-character commit SHA.";
            }
        }
        else if (Commit is not null)
        {
            yield return $"{Name}: a commit needs a repository.";
        }

        foreach (var symbol in Symbols ?? [])
        {
            if (!SymbolPrefixes.Any(p => symbol.StartsWith(p, StringComparison.Ordinal)))
            {
                yield return $"{Name}: '{symbol}' is not a documentation ID such as T:Namespace.Type.";
            }
        }
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex NamePattern();
}
