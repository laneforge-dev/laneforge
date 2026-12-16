using System.Diagnostics;

namespace Laneforge.Benchmarks.Baseline.App;

internal sealed class LaneFileLayout
{
    public const string Text10KB = "10KB";
    public const string Text3MB = "3MB";
    public const string Binary50MB = "50MB-binary";

    private LaneFileLayout(string root, string commit)
    {
        Root = root;
        Commit = commit;
    }

    public string Root { get; }

    public string Commit { get; }

    public static string PathOf(string size) => size switch
    {
        Text10KB => "src/small.cs",
        Text3MB => "src/large.json",
        _ => "assets/image.bin"
    };

    public static LaneFileLayout Create()
    {
        var root = Path.Combine(Path.GetTempPath(), "laneforge-lane-file-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Git(root, "init", "-q", "-b", "main");
        Write(root, PathOf(Text10KB), Text(10 * 1024));
        Write(root, PathOf(Text3MB), Text(3 * 1024 * 1024));
        WriteBinary(root, PathOf(Binary50MB), 50 * 1024 * 1024);
        Git(root, "add", "-A");
        Git(root, "-c", "user.name=Bench", "-c", "user.email=bench@laneforge.invalid", "commit", "-q", "-m", "Files");
        return new LaneFileLayout(root, Git(root, "rev-parse", "HEAD").Trim());
    }

    public void Delete() => Directory.Delete(Root, true);

    private static string Text(int length)
    {
        const string line = "// a line of source text in the lane file benchmark\n";
        return string.Concat(Enumerable.Repeat(line, length / line.Length + 1))[..length];
    }

    private static void Write(string root, string relativePath, string content)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private static void WriteBinary(string root, string relativePath, int length)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var bytes = new byte[length];
        new Random(91).NextBytes(bytes);
        bytes[0] = 0;
        File.WriteAllBytes(path, bytes);
    }

    private static string Git(string directory, params string[] arguments)
    {
        var info = new ProcessStartInfo("git") { WorkingDirectory = directory, UseShellExecute = false, RedirectStandardOutput = true };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed");
    }
}
