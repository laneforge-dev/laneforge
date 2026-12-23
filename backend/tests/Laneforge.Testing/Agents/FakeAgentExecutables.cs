using System.Diagnostics;

namespace Laneforge.Testing.Agents;

public static class FakeAgentExecutables
{
    private static readonly Lazy<string> Directory = new(FindDirectory);

    public static string Claude => Path("fake-claude");

    public static string ClaudeWithoutPlugin => Path("fake-claude-no-plugin");

    public static string ClaudeUsageHang => Path("fake-claude-usage-hang");

    public static string ClaudeAuthBroken => Path("fake-claude-auth-broken");

    public static string Codex => Path("fake-codex");

    public static string CodexOld => Path("fake-codex-old");

    public static string CodexReady => Path("fake-codex-ready");

    public static string CodexWithoutPlugin => Path("fake-codex-no-plugin");

    public static string CodexWithTrustedHooks => Path("fake-codex-trusted");

    public static string CodexLoggedIn => Path("fake-codex-logged-in");

    public static string GitHubCli => Path("fake-gh");

    public static string Arguments => Path("fake-args");

    public static string Editor => Path("fake-editor");

    public static Process StartSleeping() =>
        Process.Start(new ProcessStartInfo(Arguments, ["--sleep", "60000"]) { UseShellExecute = false, CreateNoWindow = true })!;

    private static string Path(string persona) =>
        System.IO.Path.Combine(Directory.Value, OperatingSystem.IsWindows() ? persona + ".exe" : persona);

    private static string FindDirectory()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory);
        var framework = output.Name;
        var configuration = output.Parent!.Name;
        for (var directory = output; directory is not null; directory = directory.Parent)
        {
            var candidate = System.IO.Path.Combine(directory.FullName, "tests", "Laneforge.FakeAgents", "bin", configuration, framework);
            if (System.IO.Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("The fake agents are not built.");
    }
}
