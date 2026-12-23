namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes;

internal static class TaskPrefixRules
{
    public const int MinimumLength = 2;
    public const int MaximumLength = 6;

    public static string Normalize(string? prefix) => prefix?.Trim().ToUpperInvariant() ?? "";

    public static bool IsValid(string prefix)
    {
        if (prefix.Length is < MinimumLength or > MaximumLength)
        {
            return false;
        }

        foreach (var character in prefix)
        {
            if (character is not ((>= 'A' and <= 'Z') or (>= '0' and <= '9')))
            {
                return false;
            }
        }

        return true;
    }
}
