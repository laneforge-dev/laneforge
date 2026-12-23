using System.Globalization;

namespace Laneforge.Git.Repositories;

internal static class GitArguments
{
    private const string RefFormat = "--format=%(HEAD)%00%(refname)%00%(objectname)%00%(committerdate:iso-strict)%00%(symref)";

    public static readonly string[] BranchesWithOriginHead = ["for-each-ref", RefFormat, "refs/heads", "refs/remotes/origin/HEAD"];

    public static readonly string[] Branches = ["for-each-ref", RefFormat, "refs/heads"];

    public static readonly string[] WorktreeList = ["worktree", "list", "--porcelain", "-z"];

    public const string StashFormat = "--format=%gd%x1f%H%x1f%gs%x1f%cI";

    public static IReadOnlyList<string> Log(GitLogRange range)
    {
        var limit = "--max-count=" + range.Limit.ToString(CultureInfo.InvariantCulture);
        var revisions = $"{range.BaseRevision}..{range.HeadRevision}";
        return range.IncludeFiles
            ? ["log", "-z", "--no-renames", "--format=%x1e%H%x1f%s%x1f%an%x1f%cI", "--name-status", limit, revisions, "--"]
            : ["log", "-z", "--no-renames", "--format=%x1e%H%x1f%s%x1f%an%x1f%cI", limit, revisions, "--"];
    }

    public static IReadOnlyList<string> Diff(GitDiffRange range) => range.Scope == GitDiffScope.Committed
        ? ["diff", "-U0", "--no-color", "--no-renames", "--no-ext-diff", "--no-textconv", "--src-prefix=a/", "--dst-prefix=b/", $"{range.Revision}...{range.HeadRevision}", "--"]
        : ["diff", "-U0", "--no-color", "--no-renames", "--no-ext-diff", "--no-textconv", "--src-prefix=a/", "--dst-prefix=b/", range.Revision, "--"];

    public static string[] VerifyCommit(string revision) => ["rev-parse", "--verify", "--quiet", revision + "^{commit}"];

    public static string[] Verify(string reference) => ["rev-parse", "--verify", "--quiet", reference];

    public static string[] Status(bool branch, bool untracked) => (branch, untracked) switch
    {
        (true, true) => ["status", "--porcelain=v2", "--branch", "-z", "--untracked-files=all", "--no-renames"],
        (true, false) => ["status", "--porcelain=v2", "--branch", "-z", "--untracked-files=no", "--no-renames"],
        (false, true) => ["status", "--porcelain=v2", "-z", "--untracked-files=all", "--no-renames"],
        _ => ["status", "--porcelain=v2", "-z", "--untracked-files=no", "--no-renames"]
    };
}
