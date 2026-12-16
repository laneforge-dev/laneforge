using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Executables;

namespace Laneforge.Agents.Codex;

[SingletonService]
internal sealed class CodexLocations(IUserEnvironment environment)
{
    public const string HomeVariable = "CODEX_HOME";

    public string Home(AgentSettings settings)
    {
        if (settings.HomePath is { Length: > 0 } home)
        {
            return home;
        }

        return environment.Variable(HomeVariable) is { Length: > 0 } variable
            ? variable
            : Path.Combine(environment.Home, ".codex");
    }

    public string Sessions(AgentSettings settings) => Path.Combine(Home(settings), "sessions");

    public string ArchivedSessions(AgentSettings settings) => Path.Combine(Home(settings), "archived_sessions");

    public string ShellSnapshots(AgentSettings settings) => Path.Combine(Home(settings), "shell_snapshots");

    public IReadOnlyDictionary<string, string?> Environment(AgentSettings settings) =>
        settings.HomePath is { Length: > 0 } home
            ? new Dictionary<string, string?>(StringComparer.Ordinal) { [HomeVariable] = home }
            : new Dictionary<string, string?>(StringComparer.Ordinal);

    public ExecutableQuery InstallQuery(AgentSettings settings) => new(CodexAgent.Definition.ExecutableName)
    {
        ConfiguredPath = settings.ExecutablePath,
        KnownDirectories = OperatingSystem.IsWindows() ? WindowsDirectories() : UnixDirectories()
    };

    private string[] UnixDirectories() =>
    [
        Path.Combine(environment.Home, ".local", "bin"),
        Path.Combine(environment.Home, ".npm-global", "bin"),
        Path.Combine(environment.Home, ".cargo", "bin"),
        "/opt/homebrew/bin",
        "/usr/local/bin"
    ];

    private string[] WindowsDirectories() =>
    [
        Path.Combine(environment.Home, ".local", "bin"),
        Path.Combine(environment.ApplicationData, "npm")
    ];
}
