namespace Laneforge.Agents.Codex;

internal static class CodexPaths
{
    public const string HomeVariable = "CODEX_HOME";

    public static string Home(AgentSettings settings) =>
        settings.HomePath is { Length: > 0 } home
            ? home
            : System.Environment.GetEnvironmentVariable(HomeVariable) is { Length: > 0 } variable
                ? variable
                : Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".codex");

    public static string Sessions(AgentSettings settings) => Path.Combine(Home(settings), "sessions");

    public static string ArchivedSessions(AgentSettings settings) => Path.Combine(Home(settings), "archived_sessions");

    public static string ShellSnapshots(AgentSettings settings) => Path.Combine(Home(settings), "shell_snapshots");

    public static IReadOnlyDictionary<string, string?> Environment(AgentSettings settings) =>
        settings.HomePath is { Length: > 0 } home
            ? new Dictionary<string, string?>(StringComparer.Ordinal) { [HomeVariable] = home }
            : new Dictionary<string, string?>(StringComparer.Ordinal);
}
