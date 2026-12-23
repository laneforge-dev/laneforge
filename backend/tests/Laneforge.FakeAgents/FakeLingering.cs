using System.Diagnostics;

namespace Laneforge.FakeAgents;

internal static class FakeLingering
{
    public const string Prompt = "LINGER:";

    public static void Start(string pidFile)
    {
        using var child = Process.Start(new ProcessStartInfo(
            Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "fake-args.exe" : "fake-args"),
            ["--sleep", "120000"])
        {
            UseShellExecute = false,
            CreateNoWindow = true
        })!;
        File.WriteAllLines(pidFile + ".new", [$"{Environment.ProcessId}", $"{child.Id}"]);
        File.Move(pidFile + ".new", pidFile, true);
    }
}
