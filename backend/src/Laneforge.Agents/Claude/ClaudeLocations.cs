using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Executables;

namespace Laneforge.Agents.Claude;

[SingletonService]
internal sealed class ClaudeLocations(IUserEnvironment environment)
{
    public string Home(AgentSettings settings) =>
        settings.HomePath is { Length: > 0 } home ? home : Path.Combine(environment.Home, ".claude");

    public string Projects(AgentSettings settings) => Path.Combine(Home(settings), "projects");

    public string Sessions(AgentSettings settings) => Path.Combine(Home(settings), "sessions");

    public string Settings(AgentSettings settings) => Path.Combine(Home(settings), "settings.json");

    public string Credentials(AgentSettings settings) => Path.Combine(Home(settings), ".credentials.json");

    public ExecutableQuery InstallQuery(AgentSettings settings) => new(ClaudeAgent.Definition.ExecutableName)
    {
        ConfiguredPath = settings.ExecutablePath,
        KnownDirectories = OperatingSystem.IsWindows() ? WindowsDirectories() : UnixDirectories()
    };

    private string[] UnixDirectories() =>
    [
        Path.Combine(environment.Home, ".local", "bin"),
        Path.Combine(environment.Home, ".claude", "local"),
        Path.Combine(environment.Home, ".npm-global", "bin"),
        "/opt/homebrew/bin",
        "/usr/local/bin"
    ];

    private string[] WindowsDirectories() =>
    [
        Path.Combine(environment.Home, ".local", "bin"),
        Path.Combine(environment.Home, ".claude", "local"),
        Path.Combine(environment.ApplicationData, "npm")
    ];
}
