using System.Buffers;

namespace Laneforge.App.Workspaces.Lanes;

internal static class BranchNameRules
{
    public const int MaxLength = 255;

    private static readonly SearchValues<char> Forbidden = SearchValues.Create(" ~^:?*[\\\u007f");

    public static bool IsValid(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > MaxLength || name == "@" || name == "HEAD" || name[0] == '-')
        {
            return false;
        }

        if (name.AsSpan().IndexOfAny(Forbidden) >= 0 || name.Contains("..", StringComparison.Ordinal) || name.Contains("@{", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in name)
        {
            if (character < ' ')
            {
                return false;
            }
        }

        if (name.EndsWith('.') || name.EndsWith('/'))
        {
            return false;
        }

        foreach (var component in name.Split('/'))
        {
            if (component.Length == 0 || component[0] == '.' || component.EndsWith(".lock", StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
