namespace Laneforge.Host.Features.Radar.Extensions;

internal static class LaneValidationRules
{
    public static void RepositoryPath(ValidationErrors errors, string? path, string propertyName)
    {
        if (errors.Require(ValidationRules.NotEmpty(path), propertyName, "Path cannot be empty."))
        {
            errors.Require(
                IsRepositoryRelative(path!),
                propertyName,
                "Path must be relative to the repository and stay inside it.");
        }
    }

    public static void CommitSha(ValidationErrors errors, string? sha, string propertyName) =>
        errors.Require(IsFullSha(sha), propertyName, "Sha must be a full commit id (40 or 64 hex characters).");

    private static bool IsRepositoryRelative(string path) =>
        !string.IsNullOrEmpty(path)
        && !Path.IsPathRooted(path)
        && !path.Contains('\\')
        && !path.Split('/').Any(segment => segment is ".." or "." or "");

    private static bool IsFullSha(string? sha) =>
        sha is { Length: 40 or 64 } && sha.All(char.IsAsciiHexDigitLower);
}
