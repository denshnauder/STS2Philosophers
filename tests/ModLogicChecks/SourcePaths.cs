internal static class SourcePaths
{
    private static readonly EnumerationOptions RecursiveCaseInsensitive = new()
    {
        RecurseSubdirectories = true,
        MatchCasing = MatchCasing.CaseInsensitive,
        MatchType = MatchType.Simple,
        IgnoreInaccessible = false,
    };

    internal static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "STS2Philosophers.csproj")))
                return directory.FullName;
            directory = directory.Parent;
        }
        throw new InvalidOperationException("The repository root is unavailable.");
    }

    internal static string Find(string root, string fileName) =>
        TryFind(root, fileName)
            ?? throw new FileNotFoundException(
                $"Source file '{fileName}' was not found under '{GetSourceRoot(root)}'.",
                fileName);

    internal static string? TryFind(string root, string fileName)
    {
        ValidateFileName(fileName);
        string srcRoot = GetSourceRoot(root);
        List<string> matches = Directory.EnumerateFiles(srcRoot, fileName, RecursiveCaseInsensitive)
            .Where(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (matches.Count == 0)
            return null;

        if (matches.Count > 1)
            throw new InvalidOperationException(
                $"Duplicate source file '{fileName}' under '{srcRoot}': {FormatRelativePaths(root, matches)}");

        string match = matches[0];
        if (!string.Equals(Path.GetFileName(match), fileName, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Source file casing mismatch for '{fileName}': found '{Path.GetRelativePath(root, match)}'.");

        return match;
    }

    internal static IReadOnlyList<string> FindAll(string root, string searchPattern)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(searchPattern);
        if (searchPattern.Contains('/') || searchPattern.Contains('\\'))
            throw new ArgumentException(
                $"Search pattern must be a file name pattern without directory separators: '{searchPattern}'.",
                nameof(searchPattern));

        string srcRoot = GetSourceRoot(root);
        List<string> matches = Directory.EnumerateFiles(srcRoot, searchPattern, RecursiveCaseInsensitive)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var byFileName = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in matches)
        {
            string name = Path.GetFileName(path);
            if (!byFileName.TryGetValue(name, out List<string>? list))
            {
                list = [];
                byFileName[name] = list;
            }
            list.Add(path);
        }

        List<string> duplicates = byFileName
            .Where(pair => pair.Value.Count > 1)
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => $"{pair.Key} ({FormatRelativePaths(root, pair.Value)})")
            .ToList();

        if (duplicates.Count > 0)
            throw new InvalidOperationException(
                $"Duplicate source files matching '{searchPattern}' under '{srcRoot}': {string.Join("; ", duplicates)}");

        return matches;
    }

    private static string GetSourceRoot(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        string srcRoot = Path.Combine(root, "src");
        if (!Directory.Exists(srcRoot))
            throw new DirectoryNotFoundException($"Source directory was not found: '{srcRoot}'.");
        return srcRoot;
    }

    private static void ValidateFileName(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (fileName.Contains('/') || fileName.Contains('\\')
            || fileName.Contains('*') || fileName.Contains('?')
            || Path.GetFileName(fileName) != fileName)
            throw new ArgumentException(
                $"Expected a single source file name without directory separators or wildcards, got '{fileName}'.",
                nameof(fileName));
    }

    private static string FormatRelativePaths(string root, IEnumerable<string> paths) =>
        string.Join(", ", paths.Select(path => Path.GetRelativePath(root, path)));
}
