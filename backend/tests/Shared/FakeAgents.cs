namespace Laneforge.Tests.Shared;

internal static class FakeAgents
{
    private static readonly Lazy<string> Directory = new(FindDirectory);

    public static string Claude => Path("fake-claude");

    public static string Codex => Path("fake-codex");

    public static string CodexLoggedIn => Path("fake-codex-logged-in");

    public static string GitHubCli => Path("fake-gh");

    public static string Arguments => Path("fake-args");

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
