using System.Diagnostics;
using System.Text.Json;

namespace Laneforge.Benchmarks.Baseline.App;

internal sealed class RadarLayout
{
    public const string Fixture = "radar/radar-30-lanes.json";

    private RadarLayout(string root, string repository, IReadOnlyList<string> lanes)
    {
        Root = root;
        Repository = repository;
        Lanes = lanes;
    }

    public string Root { get; }

    public string Repository { get; }

    public IReadOnlyList<string> Lanes { get; }

    public string WorktreeOf(string lane) => Path.Combine(Root, "worktrees", lane);

    public static RadarLayout Create(int laneCount)
    {
        var root = Path.Combine(Path.GetTempPath(), "laneforge-radar-" + Guid.NewGuid().ToString("N"));
        var repository = Path.Combine(root, "repo");
        Directory.CreateDirectory(repository);
        using var document = JsonDocument.Parse(BenchmarkFixtures.Text(Fixture));
        var lanes = document.RootElement.GetProperty("lanes").EnumerateArray().Take(laneCount).ToArray();
        Git(repository, "init", "-q", "-b", "main");
        for (var shared = 0; shared < 5; shared++)
        {
            Write(repository, $"src/shared/file-{shared}.cs", Lines("base", 40));
        }

        Git(repository, "add", "-A");
        Git(repository, "commit", "-q", "-m", "Base");
        List<string> names = [];
        foreach (var lane in lanes)
        {
            var name = lane.GetProperty("name").GetString()!;
            var worktree = Path.Combine(root, "worktrees", name);
            Git(repository, "worktree", "add", "-q", "-b", name, worktree);
            foreach (var file in lane.GetProperty("files").EnumerateArray())
            {
                var path = file.GetProperty("path").GetString()!;
                var target = Path.Combine(worktree, path);
                var existing = File.Exists(target) ? File.ReadAllText(target) : "";
                Write(worktree, path, Lines(name, file.GetProperty("additions").GetInt32()) + existing);
            }

            Git(worktree, "add", "-A");
            Git(worktree, "commit", "-q", "-m", $"Work on {name}");
            names.Add(name);
        }

        return new RadarLayout(root, repository, names);
    }

    public void Delete() => Directory.Delete(Root, true);

    private static void Write(string root, string relativePath, string content)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private static string Lines(string prefix, int count) =>
        string.Concat(Enumerable.Range(0, count).Select(index => $"// {prefix} line {index}\n"));

    private static void Git(string directory, params string[] arguments)
    {
        var info = new ProcessStartInfo("git") { WorkingDirectory = directory, UseShellExecute = false, RedirectStandardOutput = true };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        info.Environment["GIT_AUTHOR_NAME"] = "Laneforge Bench";
        info.Environment["GIT_AUTHOR_EMAIL"] = "bench@laneforge.invalid";
        info.Environment["GIT_COMMITTER_NAME"] = "Laneforge Bench";
        info.Environment["GIT_COMMITTER_EMAIL"] = "bench@laneforge.invalid";
        using var process = Process.Start(info)!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed in {directory}");
        }
    }
}
