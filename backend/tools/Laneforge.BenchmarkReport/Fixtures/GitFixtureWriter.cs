using System.Diagnostics;
using System.Globalization;
using System.Text;
using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Fixtures;

internal static class GitFixtureWriter
{
    public const int Files = 300;
    public const int Branches = 30;
    public const int Worktrees = 5;
    public const int Commits = 200;
    public const int DiscoveryRepositories = 20;

    private static readonly DateTimeOffset Epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static IReadOnlyList<string> Write(string root, int seed)
    {
        var directory = Path.Combine(root, "git");
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }

        var repository = Path.Combine(directory, "repo");
        Directory.CreateDirectory(repository);
        var random = new Random(seed + 100);
        var clock = 0;
        Git(repository, ref clock, "init", "-q", "-b", "main");
        for (var file = 0; file < Files; file++)
        {
            WriteFile(repository, $"src/folder {file % 10}/file-{file}.cs", Lines(file + random.Next(1000), 80));
        }

        Commit(repository, ref clock, "Seed");
        var baseCommit = Git(repository, ref clock, "rev-parse", "HEAD").Trim();
        for (var commit = 0; commit < Commits; commit++)
        {
            WriteFile(repository, $"src/folder {commit % 10}/file-{commit}.cs", Lines(commit + 7 + random.Next(1000), 80));
            Commit(repository, ref clock, $"Change {commit}");
        }

        for (var branch = 0; branch < Branches; branch++)
        {
            Git(repository, ref clock, "branch", $"lane/feature-{branch}");
        }

        for (var worktree = 0; worktree < Worktrees; worktree++)
        {
            Git(repository, ref clock, "worktree", "add", "-q", "-b", $"lane-{worktree}", Path.Combine(directory, $"wt/lane-{worktree}"));
        }

        for (var file = 0; file < Files; file += 2)
        {
            WriteFile(repository, $"src/folder {file % 10}/file-{file}.cs", Lines(file + 3 + random.Next(1000), 80));
        }

        for (var file = 0; file < 50; file++)
        {
            WriteFile(repository, $"untracked/new-{file}.txt", "x\n");
        }

        List<string> written = [];
        written.Add(Output(directory, repository, ref clock, "diff.out", "diff", "-U0", "--no-color", "--no-renames", "--no-ext-diff", "--src-prefix=a/", "--dst-prefix=b/", baseCommit, "--"));
        written.Add(Output(directory, repository, ref clock, "status-v2.out", "status", "--porcelain=v2", "--branch", "-z", "--untracked-files=all", "--no-renames"));
        written.Add(Output(directory, repository, ref clock, "status-v1.out", "status", "--porcelain", "-z", "--untracked-files=all", "--no-renames"));
        written.Add(Output(directory, repository, ref clock, "log.out", "log", "-z", "--no-renames", "--format=%x1e%H%x1f%s%x1f%an%x1f%cI", "--name-status", $"{baseCommit}..HEAD", "--"));
        written.Add(Output(directory, repository, ref clock, "log-headers.out", "log", "--format=%H%x1f%s%x1f%an%x1f%cI", $"{baseCommit}..HEAD", "--"));
        written.Add(Output(directory, repository, ref clock, "log-name-status.out", "diff", "--name-status", "-z", "--no-renames", $"{baseCommit}..HEAD", "--"));
        written.Add(Output(directory, repository, ref clock, "worktree-list.out", "worktree", "list", "--porcelain", "-z"));
        written.Add(Output(directory, repository, ref clock, "for-each-ref.out", "for-each-ref", "--format=%(HEAD)%00%(refname)%00%(objectname)%00%(committerdate:iso-strict)%00%(symref)", "refs/heads"));
        written.Add(Output(directory, repository, ref clock, "for-each-ref-names.out", "for-each-ref", "--format=%(refname)%00%(objectname)", "refs/heads"));
        written.Add(WriteDiscoveryFolder(Path.Combine(root, "discover"), ref clock));
        return written;
    }

    private static string WriteDiscoveryFolder(string folder, ref int clock)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }

        for (var index = 0; index < DiscoveryRepositories; index++)
        {
            var repository = Path.Combine(folder, index % 2 == 0 ? "" : "nested", $"repo-{index:00}");
            Directory.CreateDirectory(repository);
            Git(repository, ref clock, "init", "-q", "-b", "main");
            WriteFile(repository, "README.md", $"# Repository {index}\n");
            Commit(repository, ref clock, "Initial commit");
        }

        WriteFile(folder, "notes/readme.txt", "not a repository\n");
        return folder;
    }

    private static string Output(string directory, string repository, ref int clock, string name, params string[] arguments)
    {
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, Git(repository, ref clock, ["-c", "core.quotepath=off", .. arguments]), new UTF8Encoding(false));
        return path;
    }

    private static void Commit(string repository, ref int clock, string message)
    {
        Git(repository, ref clock, "add", "-A");
        Git(repository, ref clock, "commit", "-q", "--allow-empty", "-m", message);
    }

    private static void WriteFile(string repository, string relativePath, string content)
    {
        var path = Path.Combine(repository, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, new UTF8Encoding(false));
    }

    private static string Git(string repository, ref int clock, params string[] arguments)
    {
        var date = Epoch.AddMinutes(clock++).ToString("yyyy-MM-ddTHH:mm:ssK", CultureInfo.InvariantCulture);
        var info = new ProcessStartInfo("git")
        {
            WorkingDirectory = repository,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        info.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        info.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        info.Environment["GIT_AUTHOR_NAME"] = "Laneforge Bench";
        info.Environment["GIT_AUTHOR_EMAIL"] = "bench@laneforge.invalid";
        info.Environment["GIT_COMMITTER_NAME"] = "Laneforge Bench";
        info.Environment["GIT_COMMITTER_EMAIL"] = "bench@laneforge.invalid";
        info.Environment["GIT_AUTHOR_DATE"] = date;
        info.Environment["GIT_COMMITTER_DATE"] = date;
        using var process = Process.Start(info) ?? throw new ReportException("git did not start");
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new ReportException($"git {string.Join(' ', arguments)} failed: {error.Result}");
        }

        return output;
    }

    private static string Lines(int seed, int count)
    {
        var builder = new StringBuilder();
        for (var line = 0; line < count; line++)
        {
            builder.Append("line ").Append((seed * 31 + line) % (line % 7 == 0 ? 97 : 1_000_003)).Append('\n');
        }

        return builder.ToString();
    }
}
