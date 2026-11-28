namespace Kea.Tooling;

public static class RepositoryRoot
{
    /// <summary>The folder that holds <c>Kea.slnx</c>: <paramref name="explicitRoot"/> when given, else the nearest
    /// folder at or above the current directory.</summary>
    public static string Find(string? explicitRoot)
    {
        if (explicitRoot is not null)
        {
            return Path.GetFullPath(explicitRoot);
        }

        for (var directory = new DirectoryInfo(Environment.CurrentDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Kea.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Kea.slnx is not in the current directory or above it. Pass --root.");
    }
}
