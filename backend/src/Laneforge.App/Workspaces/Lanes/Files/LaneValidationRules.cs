using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files;

internal static class LaneValidationRules
{
    public static void RepositoryPath(ref ValidationErrors errors, string? path, string propertyName)
    {
        if (errors.Require(ValidationRules.NotEmpty(path), propertyName, ValidationTexts.PathRequired))
        {
            errors.Require(IsRepositoryRelative(path!), propertyName, ValidationTexts.PathNotRelative);
        }
    }

    public static void CommitSha(ref ValidationErrors errors, string? sha, string propertyName) =>
        errors.Require(IsFullSha(sha), propertyName, ValidationTexts.CommitInvalid);

    public static bool IsRepositoryRelative(string path)
    {
        if (string.IsNullOrEmpty(path) || Path.IsPathRooted(path) || path.Contains('\\'))
        {
            return false;
        }

        var remaining = path.AsSpan();
        while (true)
        {
            var end = remaining.IndexOf('/');
            var segment = end < 0 ? remaining : remaining[..end];
            if (segment is "" or "." or "..")
            {
                return false;
            }

            if (end < 0)
            {
                return true;
            }

            remaining = remaining[(end + 1)..];
        }
    }

    private static bool IsFullSha(string? sha)
    {
        if (sha is not { Length: 40 or 64 })
        {
            return false;
        }

        foreach (var character in sha)
        {
            if (!char.IsAsciiHexDigitLower(character))
            {
                return false;
            }
        }

        return true;
    }
}
