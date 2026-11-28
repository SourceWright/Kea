namespace Kea.Benchmarks.Tests;

internal static class TestPaths
{
    /// <summary>The folder that holds Kea.slnx, found from the test assembly's folder.</summary>
    public static string RepositoryRoot { get; } = Find();

    private static string Find()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Kea.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Kea.slnx is not above the test assembly.");
    }
}
