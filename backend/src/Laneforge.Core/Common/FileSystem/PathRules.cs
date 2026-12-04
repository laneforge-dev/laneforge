using Laneforge.Core.Abstraction.FileSystem;

namespace Laneforge.Core.Common.FileSystem;

internal abstract class PathRules(char separator, StringComparison comparison) : IPathRules
{
    public StringComparison Comparison => comparison;

    public string Normalize(string path)
    {
        var normalized = NormalizeSeparators(path);
        var end = normalized.Length;
        while (end > 0 && normalized[end - 1] == separator && !IsRoot(normalized[..end]))
        {
            end--;
        }

        return end == normalized.Length ? normalized : normalized[..end];
    }

    public bool AreSame(string first, string second) =>
        string.Equals(Normalize(first), Normalize(second), comparison);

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

    protected abstract string NormalizeSeparators(string path);

    protected abstract bool IsRoot(string path);

    private string WithTrailingSeparator(string path) => path.EndsWith(separator) ? path : path + separator;
}
