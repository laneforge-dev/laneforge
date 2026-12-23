namespace Laneforge.Git.Overlaps;

[SingletonService]
internal sealed class LaneChangeReader(GitServices services)
{
    public async Task<RadarLaneChanges> ReadAsync(RadarLaneQuery query, CancellationToken cancellationToken)
    {
        var repository = new GitContext(services, query.RepositoryPath, null, false);
        var divergence = await GitRevisions.DivergenceAsync(repository, query.BaseCommit, query.HeadCommit, cancellationToken);
        var mergeBase = query.MergeBase is { } known
            ? known.Commit
            : await repository.ReadAsync<SingleLineParser, string?>(
                GitCommand.MergeBase,
                ["merge-base", query.BaseCommit, query.HeadCommit],
                GitExitCodes.ZeroOrOne,
                cancellationToken);
        var committed = (await GitDiffReader.ReadAsync(repository, GitDiffRange.Committed(query.BaseCommit, query.HeadCommit), cancellationToken)).Complete();
        if (query.WorktreePath is not { } worktreePath)
        {
            return Build(query, mergeBase, divergence, committed, [], DiffsOf(committed), false, GitOperationKind.None, 0);
        }

        var worktree = repository.At(worktreePath);
        var status = await worktree.ReadAsync<StatusParser, StatusParseResult>(GitCommand.Status, GitArguments.Status(false, true), cancellationToken);
        var uncommitted = NestedWorktreeFilter.Apply(status);
        var operation = await GitStatusReader.OperationAsync(worktree, cancellationToken);
        var combined = (await GitDiffReader.ReadAsync(worktree, GitDiffRange.WorkingTree(mergeBase ?? query.BaseCommit), cancellationToken)).Complete();
        var diffs = DiffsOf(combined);
        foreach (var change in uncommitted)
        {
            if (change.Kind == GitChangeKind.Added && !diffs.ContainsKey(change.Path))
            {
                diffs[change.Path] = await UntrackedFileCounter.CountAsync(worktreePath, change.Path, services.BufferPool, cancellationToken);
            }
        }

        return Build(query, mergeBase, divergence, committed, uncommitted, diffs, uncommitted.Count > 0, operation, status.Conflicted.Count);
    }

    private static Dictionary<string, GitFileDiff> DiffsOf(IReadOnlyList<DiffFile> files)
    {
        var diffs = new Dictionary<string, GitFileDiff>(files.Count, StringComparer.Ordinal);
        foreach (var file in files)
        {
            diffs[file.Path] = file.ToPublic();
        }

        return diffs;
    }

    private static RadarLaneChanges Build(
        RadarLaneQuery query,
        string? mergeBase,
        GitDivergence divergence,
        IReadOnlyList<DiffFile> committed,
        IReadOnlyList<GitFileChange> uncommitted,
        Dictionary<string, GitFileDiff> diffs,
        bool hasUncommittedChanges,
        GitOperationKind operation,
        int conflictCount)
    {
        var committedChanges = new GitFileChange[committed.Count];
        for (var index = 0; index < committed.Count; index++)
        {
            committedChanges[index] = new GitFileChange(committed[index].Path, committed[index].Kind);
        }

        var files = LaneFileMerger.Merge(committedChanges, uncommitted, diffs);
        return new RadarLaneChanges(query.Key, query.DisplayName, query.HeadCommit, mergeBase, divergence, hasUncommittedChanges, files, diffs, operation, conflictCount);
    }
}
