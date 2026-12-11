using System.Diagnostics;

namespace Laneforge.Tests.Shared;

internal sealed class GitTestRepository : IDisposable
{
    private readonly string _rootPath;

    private GitTestRepository(string rootPath, string path)
    {
        _rootPath = rootPath;
        Path = path;
    }

    public string Path { get; }

    public string RootPath => _rootPath;

    public static GitTestRepository Create(string baseBranch = "main")
    {
        var rootPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        var repositoryPath = System.IO.Path.Combine(rootPath, "repo");
        Directory.CreateDirectory(repositoryPath);

        RunGit(repositoryPath, "init", "--quiet", "--initial-branch", baseBranch);
        var canonicalPath = TopLevel(repositoryPath);

        var repository = new GitTestRepository(rootPath, canonicalPath);
        repository.WriteFile("README.md", "# Test\n");
        repository.WriteFile("src/App.cs", "class App {}\n");
        repository.CommitAll("Initial commit");
        return repository;
    }

    public void WriteFile(string relativePath, string content, string? worktreePath = null)
    {
        var fullPath = System.IO.Path.Combine(worktreePath ?? Path, relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }

    public void DeleteFile(string relativePath, string? worktreePath = null) =>
        File.Delete(System.IO.Path.Combine(worktreePath ?? Path, relativePath));

    public void CommitAll(string message, string? worktreePath = null)
    {
        Git(worktreePath, "add", "--all");
        Git(worktreePath, "commit", "--quiet", "--message", message);
    }

    public void CreateBranch(string name) => Git(null, "branch", name);

    public void Checkout(string branch, string? worktreePath = null) => Git(worktreePath, "checkout", "--quiet", branch);

    public string AddWorktree(string folderName, string newBranch, string startPoint = "HEAD")
    {
        var worktreePath = System.IO.Path.Combine(_rootPath, "worktrees", folderName);
        Git(null, "worktree", "add", "--quiet", "-b", newBranch, worktreePath, startPoint);
        return TopLevel(worktreePath);
    }

    public string AddNestedWorktree(string relativeFolder, string newBranch)
    {
        var worktreePath = System.IO.Path.Combine(Path, relativeFolder);
        Git(null, "worktree", "add", "--quiet", "-b", newBranch, worktreePath);
        return TopLevel(worktreePath);
    }

    public string AddDetachedWorktree(string folderName, string startPoint = "HEAD")
    {
        var worktreePath = System.IO.Path.Combine(_rootPath, "worktrees", folderName);
        Git(null, "worktree", "add", "--quiet", "--detach", worktreePath, startPoint);
        return TopLevel(worktreePath);
    }

    public string AddOrigin()
    {
        var originPath = System.IO.Path.Combine(_rootPath, "origin.git");
        RunGit(_rootPath, "init", "--quiet", "--bare", originPath);
        Git(null, "remote", "add", "origin", originPath);
        Git(null, "push", "--quiet", "--set-upstream", "origin", "HEAD");
        return originPath;
    }

    public string Clone(string folderName)
    {
        var clonePath = System.IO.Path.Combine(_rootPath, folderName);
        RunGit(_rootPath, "clone", "--quiet", System.IO.Path.Combine(_rootPath, "origin.git"), clonePath);
        return TopLevel(clonePath);
    }

    public void WriteHook(string name, string script)
    {
        var hooksPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Path, Git(null, "rev-parse", "--git-common-dir").Trim(), "hooks"));
        Directory.CreateDirectory(hooksPath);
        var hookPath = System.IO.Path.Combine(hooksPath, name);
        File.WriteAllText(hookPath, script.ReplaceLineEndings("\n"));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(hookPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    public string Git(string? worktreePath, params string[] arguments) => RunGit(worktreePath ?? Path, arguments);

    public void Dispose()
    {
        try
        {
            TestDirectory.Delete(_rootPath);
        }
        catch (IOException)
        {
        }
    }

    private static string TopLevel(string workingDirectory) =>
        System.IO.Path.GetFullPath(RunGit(workingDirectory, "rev-parse", "--show-toplevel").Trim());

    private static string RunGit(string workingDirectory, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in (string[])
                 ["-c", "user.name=Laneforge Test", "-c", "user.email=test@laneforge.dev", "-c", "commit.gpgsign=false", .. arguments])
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["GIT_CONFIG_GLOBAL"] = "/dev/null";
        startInfo.Environment["GIT_CONFIG_NOSYSTEM"] = "1";

        using var process = Process.Start(startInfo)!;
        var standardError = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed: {standardError.Result}");
        }

        return output;
    }
}
