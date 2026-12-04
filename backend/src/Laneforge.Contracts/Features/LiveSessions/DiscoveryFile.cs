namespace Laneforge.Contracts.Features.LiveSessions;

public static class DiscoveryFile
{
    public const string PathVariable = "LANEFORGE_HOOK_FILE";

    public static string ResolvePath() =>
        Environment.GetEnvironmentVariable(PathVariable) is { Length: > 0 } path
            ? path
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".laneforge", "hook.json");
}
