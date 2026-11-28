using System.Text.Json;

namespace Kea.Evals;

/// <summary>The score of an answer check: the last JSON array of strings in the reply against the expected items.</summary>
public sealed record AnswerScore(bool Passed, double Precision, double Recall, IReadOnlyList<string> Missing, IReadOnlyList<string> Extra, string? Error)
{
    public static AnswerScore Score(string? reply, IReadOnlyList<string> expected)
    {
        var answer = LastStringArray(reply ?? "");
        if (answer is null)
        {
            return new AnswerScore(false, 0, 0, expected, [], "The reply has no JSON array of strings.");
        }

        var given = answer.Select(a => a.Trim()).Where(a => a.Length > 0).ToHashSet(StringComparer.Ordinal);
        var wanted = expected.ToHashSet(StringComparer.Ordinal);
        var hits = given.Count(wanted.Contains);
        var missing = wanted.Where(w => !given.Contains(w)).Order(StringComparer.Ordinal).ToList();
        var extra = given.Where(g => !wanted.Contains(g)).Order(StringComparer.Ordinal).ToList();
        return new AnswerScore(
            missing.Count == 0 && extra.Count == 0,
            given.Count == 0 ? 0 : (double)hits / given.Count,
            (double)hits / wanted.Count,
            missing,
            extra,
            null);
    }

    /// <summary>The last top-level <c>[...]</c> in <paramref name="text"/> that parses as an array of strings.</summary>
    public static IReadOnlyList<string>? LastStringArray(string text)
    {
        for (var end = text.LastIndexOf(']'); end >= 0; end = end > 0 ? text.LastIndexOf(']', end - 1) : -1)
        {
            for (var start = text.LastIndexOf('[', end); start >= 0; start = start > 0 ? text.LastIndexOf('[', start - 1) : -1)
            {
                try
                {
                    if (JsonSerializer.Deserialize<string[]>(text[start..(end + 1)]) is { } items)
                    {
                        return items;
                    }
                }
                catch (JsonException)
                {
                    // Not this span. Try a wider one.
                }
            }
        }

        return null;
    }
}
