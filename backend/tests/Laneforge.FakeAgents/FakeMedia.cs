namespace Laneforge.FakeAgents;

internal static class FakeMedia
{
    public const string ToolImagePrompt = "MEDIA_IMAGE";
    public const string GeneratePrompt = "MEDIA_GENERATE";
    public const string GenerateFailPrompt = "MEDIA_GENERATE_FAIL";
    public const string WritePrompt = "MEDIA_WRITE";
    public const string MentionPrompt = "MEDIA_MENTION";
    public const string DirectoryVariable = "FAKE_AGENT_MEDIA_DIR";

    public const string PngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    public static string Directory
    {
        get
        {
            var directory = Environment.GetEnvironmentVariable(DirectoryVariable) is { Length: > 0 } configured
                ? configured
                : Path.Combine(Path.GetTempPath(), "laneforge-fake-media", Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            System.IO.Directory.CreateDirectory(directory);
            return directory;
        }
    }

    public static string WriteImage(string name)
    {
        var path = Path.Combine(Directory, name);
        File.WriteAllBytes(path, Convert.FromBase64String(PngBase64));
        return path;
    }

    public static string WriteText(string name, string content)
    {
        var path = Path.Combine(Directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
