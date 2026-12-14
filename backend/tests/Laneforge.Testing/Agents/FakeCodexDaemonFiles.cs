namespace Laneforge.Testing.Agents;

public static class FakeCodexDaemonFiles
{
    public const string Status = "fake-daemon.json";
    public const string Commands = "fake-daemon-commands.log";
    public const string Queue = "fake-queue.log";

    public static void WriteStatus(string codexHome, string json)
    {
        Directory.CreateDirectory(codexHome);
        File.WriteAllText(Path.Combine(codexHome, Status), json);
    }

    public static string? ReadCommands(string codexHome) => ReadIfExists(Path.Combine(codexHome, Commands));

    public static string? ReadQueue(string codexHome) => ReadIfExists(Path.Combine(codexHome, Queue));

    private static string? ReadIfExists(string path) => File.Exists(path) ? File.ReadAllText(path) : null;
}
