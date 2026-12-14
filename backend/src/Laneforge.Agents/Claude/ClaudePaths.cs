namespace Laneforge.Agents.Claude;

internal static class ClaudePaths
{
    public static string Home(AgentSettings settings) =>
        settings.HomePath is { Length: > 0 } home
            ? home
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");

    public static string Projects(AgentSettings settings) => Path.Combine(Home(settings), "projects");

    public static string Sessions(AgentSettings settings) => Path.Combine(Home(settings), "sessions");

    public static string Settings(AgentSettings settings) => Path.Combine(Home(settings), "settings.json");

    public static string Credentials(AgentSettings settings) => Path.Combine(Home(settings), ".credentials.json");
}
