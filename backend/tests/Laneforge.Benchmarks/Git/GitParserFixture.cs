using System.Text;
using Laneforge.Testing.Git;

namespace Laneforge.Benchmarks.Git;

internal sealed class GitParserFixture : IDisposable
{
    private const int Files = 300;
    private const int Branches = 30;
    private const int Worktrees = 5;
    private const int Commits = 200;

    private readonly GitTestRepository _repository;

    public GitParserFixture()
    {
        _repository = GitTestRepository.Create();
        for (var file = 0; file < Files; file++)
        {
            _repository.WriteFile($"src/folder {file % 10}/file-{file}.cs", Lines(file, 80));
        }

        _repository.CommitAll("Seed");
        var baseCommit = _repository.Head();
        for (var commit = 0; commit < Commits; commit++)
        {
            _repository.WriteFile($"src/folder {commit % 10}/file-{commit}.cs", Lines(commit + 7, 80));
            _repository.CommitAll($"Change {commit}");
        }

        for (var branch = 0; branch < Branches; branch++)
        {
            _repository.CreateBranch($"lane/feature-{branch}");
        }

        for (var worktree = 0; worktree < Worktrees; worktree++)
        {
            _repository.AddWorktree($"lane {worktree}", $"wt/lane-{worktree}");
        }

        for (var file = 0; file < Files; file += 2)
        {
            _repository.WriteFile($"src/folder {file % 10}/file-{file}.cs", Lines(file + 3, 80));
        }

        for (var file = 0; file < 50; file++)
        {
            _repository.WriteFile($"untracked/new-{file}.txt", "x\n");
        }

        Diff = Raw("diff", "-U0", "--no-color", "--no-renames", "--no-ext-diff", "--src-prefix=a/", "--dst-prefix=b/", baseCommit, "--");
        StatusV2 = Raw("status", "--porcelain=v2", "--branch", "-z", "--untracked-files=all", "--no-renames");
        StatusV1 = Raw("status", "--porcelain", "-z", "--untracked-files=all", "--no-renames");
        Log = Raw("log", "-z", "--no-renames", "--format=%x1e%H%x1f%s%x1f%an%x1f%cI", "--name-status", $"{baseCommit}..HEAD", "--");
        LogHeaders = Raw("log", "--format=%H%x1f%s%x1f%an%x1f%cI", $"{baseCommit}..HEAD", "--");
        LogNameStatus = Raw("diff", "--name-status", "-z", "--no-renames", $"{baseCommit}..HEAD", "--");
        WorktreeList = Raw("worktree", "list", "--porcelain", "-z");
        ForEachRef = Raw("for-each-ref", "--format=%(HEAD)%00%(refname)%00%(objectname)%00%(committerdate:iso-strict)%00%(symref)", "refs/heads");
        ForEachRefBaseline = Raw("for-each-ref", "--format=%(refname)%00%(objectname)", "refs/heads");
    }

    public byte[] Diff { get; }

    public byte[] StatusV2 { get; }

    public byte[] StatusV1 { get; }

    public byte[] Log { get; }

    public byte[] LogHeaders { get; }

    public byte[] LogNameStatus { get; }

    public byte[] WorktreeList { get; }

    public byte[] ForEachRef { get; }

    public byte[] ForEachRefBaseline { get; }

    public void Dispose() => _repository.Dispose();

    private byte[] Raw(params string[] arguments) =>
        Encoding.UTF8.GetBytes(_repository.Git(null, ["-c", "core.quotepath=off", .. arguments]));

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
