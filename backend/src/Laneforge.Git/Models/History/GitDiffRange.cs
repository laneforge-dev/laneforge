namespace Laneforge.Git.Models.History;

public sealed record GitDiffRange(GitDiffScope Scope, string Revision, string? HeadRevision)
{
    public static GitDiffRange Committed(string baseRevision, string headRevision) => new(GitDiffScope.Committed, baseRevision, headRevision);
    public static GitDiffRange WorkingTree(string revision) => new(GitDiffScope.WorkingTree, revision, null);
}
