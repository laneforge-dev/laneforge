using System.Diagnostics;
using Laneforge.Testing.Files;

namespace Laneforge.Testing.Git;

public sealed class GitTestRepository : IDisposable
{
    private readonly string _rootPath;

    private GitTestRepository(string rootPath, string path, string baseBranch)
    {
        _rootPath = rootPath;
        Path = path;
        BaseBranch = baseBranch;
    }

    public string Path { get; }

    public string BaseBranch { get; }

    public string RootPath => _rootPath;

    public static GitTestRepository Create(string baseBranch = "main")
    {
        var rootPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        var repositoryPath = System.IO.Path.Combine(rootPath, "repo");
        Directory.CreateDirectory(repositoryPath);

        RunGit(repositoryPath, "init", "--quiet", "--initial-branch", baseBranch);
        var canonicalPath = TopLevel(repositoryPath);

        var repository = new GitTestRepository(rootPath, canonicalPath, baseBranch);
        repository.WriteFile("README.md", "# Test\n");
        repository.WriteFile("src/App.cs", "class App {}\n");
        repository.CommitAll("Initial commit");
        return repository;
    }

    public GitTestRepository WriteFile(string relativePath, string content, string? worktreePath = null)
    {
        var fullPath = System.IO.Path.Combine(worktreePath ?? Path, relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
        return this;
    }

    public void DeleteFile(string relativePath, string? worktreePath = null) =>
        File.Delete(System.IO.Path.Combine(worktreePath ?? Path, relativePath));

    public GitTestRepository CommitAll(string message, string? worktreePath = null)
    {
        Git(worktreePath, "add", "--all");
        Git(worktreePath, "commit", "--quiet", "--message", message);
        return this;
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
        RunGit(_rootPath, "init", "--quiet", "--bare", "--initial-branch", BaseBranch, originPath);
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

    public string? TryGit(string? worktreePath, params string[] arguments)
    {
        try
        {
            return RunGit(worktreePath ?? Path, arguments);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public GitTestRepository WithConflictOn(string branch, string relativePath)
    {
        Git(null, "branch", branch);
        var current = Git(null, "branch", "--show-current").Trim();
        Checkout(branch);
        WriteFile(relativePath, "theirs\n");
        CommitAll($"Change {relativePath} on {branch}");
        Checkout(current);
        WriteFile(relativePath, "ours\n");
        CommitAll($"Change {relativePath} on {current}");
        return this;
    }

    public GitTestRepository WithUntracked(string relativePath, string content = "untracked\n", string? worktreePath = null) =>
        WriteFile(relativePath, content, worktreePath);

    public GitTestRepository WithMergeInProgress(string relativePath = "conflict.txt")
    {
        WithConflictOn("conflicting", relativePath);
        TryGit(null, "merge", "--no-edit", "conflicting");
        return this;
    }

    public GitTestRepository WithRebaseConfig(string value = "true")
    {
        Git(null, "config", "pull.rebase", value);
        return this;
    }

    public GitTestRepository WithRemote()
    {
        AddOrigin();
        return this;
    }

    public GitTestRepository WithStash(string message, string relativePath = "stashed.txt")
    {
        WriteFile(relativePath, "stashed\n");
        Git(null, "stash", "push", "--include-untracked", "--message", message);
        return this;
    }

    public string Head(string? worktreePath = null) => Git(worktreePath, "rev-parse", "HEAD").Trim();

    public string Git(string? worktreePath, params string[] arguments) => RunGit(worktreePath ?? Path, arguments);

    public string Git(params string[] arguments) => RunGit(Path, arguments);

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

        foreach (var (name, value) in GitTestEnvironment.Variables)
        {
            startInfo.Environment[name] = value;
        }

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
