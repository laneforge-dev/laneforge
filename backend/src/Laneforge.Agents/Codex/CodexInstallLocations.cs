using Laneforge.Common.Executables;

namespace Laneforge.Agents.Codex;

internal static class CodexInstallLocations
{
    public static ExecutableQuery Query(AgentSettings settings) => new(CodexAgent.Definition.ExecutableName)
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
            Path.Combine(home, ".npm-global", "bin"),
            Path.Combine(home, ".cargo", "bin"),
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
            Path.Combine(appData, "npm")
        ];
    }
}
