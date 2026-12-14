using Laneforge.Common.Executables;

namespace Laneforge.Agents.Claude;

internal static class ClaudeInstallLocations
{
    public static ExecutableQuery Query(AgentSettings settings) => new(ClaudeAgent.Definition.ExecutableName)
    {
        ConfiguredPath = settings.ExecutablePath,
        KnownDirectories = OperatingSystem.IsWindows() ? WindowsDirectories() : UnixDirectories()
    };

    private static string[] UnixDirectories()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return
        [
            Path.Combine(home, ".local", "bin"),
            Path.Combine(home, ".claude", "local"),
            Path.Combine(home, ".npm-global", "bin"),
            "/opt/homebrew/bin",
            "/usr/local/bin"
        ];
    }

    private static string[] WindowsDirectories()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return
        [
            Path.Combine(home, ".local", "bin"),
            Path.Combine(home, ".claude", "local"),
            Path.Combine(appData, "npm")
        ];
    }
}
