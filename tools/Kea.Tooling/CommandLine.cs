using System.Globalization;

namespace Kea.Tooling;

/// <summary>Parses <c>command --name value --flag</c>. A name can repeat, for example <c>--symbol A --symbol B</c>.</summary>
public sealed class CommandLine
{
    private readonly Dictionary<string, List<string>> options;

    private CommandLine(string? command, Dictionary<string, List<string>> options)
    {
        Command = command;
        this.options = options;
    }

    public string? Command { get; }

    public static CommandLine Parse(IReadOnlyList<string> args)
    {
        var options = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        string? command = null;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                if (command is not null)
                {
                    throw new ArgumentException($"Unexpected argument '{arg}'.");
                }

                command = arg;
                continue;
            }

            var name = arg[2..];
            var hasValue = i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
            var value = hasValue ? args[++i] : "true";
            if (!options.TryGetValue(name, out var values))
            {
                values = [];
                options[name] = values;
            }

            values.Add(value);
        }

        return new CommandLine(command, options);
    }

    public string? Get(string name) => options.TryGetValue(name, out var values) ? values[^1] : null;

    public IReadOnlyList<string> GetAll(string name) => options.TryGetValue(name, out var values) ? values : [];

    public bool Has(string name) => options.ContainsKey(name);

    public string Require(string name) => Get(name) ?? throw new ArgumentException($"--{name} is required.");

    public int GetInt(string name, int fallback) =>
        Get(name) is { } text ? int.Parse(text, CultureInfo.InvariantCulture) : fallback;

    public double GetDouble(string name, double fallback) =>
        Get(name) is { } text ? double.Parse(text, CultureInfo.InvariantCulture) : fallback;
}
