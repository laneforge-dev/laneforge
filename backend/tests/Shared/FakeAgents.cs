namespace Laneforge.Tests.Shared;

internal static class FakeAgents
{
    private static readonly Lazy<string> ClaudePath = new(() => Prepare("fake-claude.sh"));

    private static readonly Lazy<string> CodexPath = new(() => Prepare("fake-codex.sh"));

    private static readonly Lazy<string> CodexLoggedInPath = new(() =>
    {
        _ = CodexPath.Value;
        return Prepare("fake-codex-logged-in.sh");
    });

    private static readonly Lazy<string> GitHubCliPath = new(() => Prepare("fake-gh.sh"));

    public static string Claude => ClaudePath.Value;

    public static string GitHubCli => GitHubCliPath.Value;

    public static string Codex => CodexPath.Value;

    public static string CodexLoggedIn => CodexLoggedInPath.Value;

    private static string Prepare(string fileName)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                path,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
                | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
        }

        return path;
    }
}
