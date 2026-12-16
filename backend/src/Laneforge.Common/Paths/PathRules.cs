using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Common.Paths;

internal abstract class PathRules(char separator, StringComparison comparison, IEqualityComparer<string> comparer) : IPathRules
{
    public StringComparison Comparison => comparison;
    public IEqualityComparer<string> PathComparer => comparer;

    public string Normalize(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var normalized = NormalizePlatformPath(Path.GetFullPath(path));
        var end = normalized.Length;
        while (end > 0 && normalized[end - 1] == separator && !IsRoot(normalized[..end]))
        {
            end--;
        }

        return end == normalized.Length ? normalized : normalized[..end];
    }

    public PathKey Key(string path) => new(Normalize(path), comparer);

    public bool AreSame(string first, string second) => string.Equals(Normalize(first), Normalize(second), comparison);

    public bool IsSameOrUnder(string path, string root)
    {
        var normalizedPath = Normalize(path);
        var normalizedRoot = Normalize(root);
        return string.Equals(normalizedPath, normalizedRoot, comparison)
               || normalizedPath.StartsWith(WithTrailingSeparator(normalizedRoot), comparison);
    }

    public string? RelativeChildPath(string path, string root)
    {
        var normalizedPath = Normalize(path);
        var prefix = WithTrailingSeparator(Normalize(root));
        return normalizedPath.Length > prefix.Length && normalizedPath.StartsWith(prefix, comparison)
            ? normalizedPath[prefix.Length..].Replace(separator, '/')
            : null;
    }

    protected abstract string NormalizePlatformPath(string path);
    protected abstract bool IsRoot(string path);

    private string WithTrailingSeparator(string path) => path.EndsWith(separator) ? path : path + separator;
}
