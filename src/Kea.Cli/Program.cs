using System.Reflection;

var version = typeof(Program).Assembly
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

if (args is ["--version"])
{
    Console.WriteLine(version);
    return 0;
}

Console.WriteLine($"""
    Kea {version}
    An AI-first, headless engine for .NET.

    Kea is in phase 0: the repository, the benchmark harness and the eval set.
    The engine and its MCP server come in phase 1. See docs/roadmap.md.

    Usage:
      kea --version   Show the version.
    """);
return args.Length == 0 ? 0 : 1;
