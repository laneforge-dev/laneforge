using Laneforge.Core.Git;

namespace Laneforge.Core.Radar;

[SingletonService]
internal sealed class ConflictRadarAnalyzer(IGitRepositoryReader gitReader, TimeProvider timeProvider, IPathRules pathRules)
{
    private const string BranchLanePrefix = "branch:";
    private const string WorktreeLanePrefix = "worktree:";

    public async Task<RadarSnapshot> AnalyzeAsync(RadarRepository repository, CancellationToken cancellationToken)
    {
        try
        {
            var baseCommit = await gitReader.FindBranchCommitAsync(repository.Path, repository.BaseBranch, cancellationToken)
                             ?? throw new InvalidOperationException($"The base branch '{repository.BaseBranch}' does not exist anymore.");

            var lanes = await CollectLanesAsync(repository, baseCommit, cancellationToken);

            return new RadarSnapshot(
                repository.Id,
                repository.BaseBranch,
                baseCommit,
                timeProvider.GetUtcNow(),
                lanes,
                OverlapDetector.Detect(lanes),
                null);
        }
        catch (Exception exception) when (exception is GitCommandException or InvalidOperationException or IOException)
        {
            return new RadarSnapshot(
                repository.Id,
                repository.BaseBranch,
                string.Empty,
                timeProvider.GetUtcNow(),
                [],
                [],
                exception.Message);
        }
    }

    private async Task<IReadOnlyList<Lane>> CollectLanesAsync(
        RadarRepository repository,
        string baseCommit,
        CancellationToken cancellationToken)
    {
        List<GitWorktree> worktrees =
        [
            .. (await gitReader.GetWorktreesAsync(repository.Path, cancellationToken))
                .Where(worktree => worktree is { IsBare: false, IsPrunable: false })
        ];
        var branches = await gitReader.GetLocalBranchesAsync(repository.Path, cancellationToken);

        List<string> allWorktreePaths = [.. worktrees.Select(worktree => worktree.Path)];
        var worktreeByBranch = worktrees
            .Where(worktree => worktree.Branch is not null)
            .ToDictionary(worktree => worktree.Branch!, StringComparer.Ordinal);

        List<Lane> lanes = [];

        foreach (var branch in branches)
        {
            var worktree = worktreeByBranch.GetValueOrDefault(branch.Name);
            var lane = await AnalyzeLaneAsync(
                repository.Path,
                baseCommit,
                BranchLanePrefix + branch.Name,
                branch.Name,
                branch.Name,
                branch.HeadCommit,
                worktree,
                allWorktreePaths,
                cancellationToken);

            var isBaseBranch = string.Equals(branch.Name, repository.BaseBranch, StringComparison.Ordinal);
            if (!isBaseBranch || lane.HasUncommittedChanges)
            {
                lanes.Add(lane);
            }
        }

        foreach (var worktree in worktrees.Where(worktree => worktree.Branch is null))
        {
            lanes.Add(await AnalyzeLaneAsync(
                repository.Path,
                baseCommit,
                WorktreeLanePrefix + worktree.Path,
                Path.GetFileName(worktree.Path),
                null,
                worktree.HeadCommit,
                worktree,
                allWorktreePaths,
                cancellationToken));
        }

        return [.. lanes.OrderBy(lane => lane.Name, StringComparer.Ordinal)];
    }

    private async Task<Lane> AnalyzeLaneAsync(
        string repositoryPath,
        string baseCommit,
        string laneId,
        string laneName,
        string? branch,
        string headCommit,
        GitWorktree? worktree,
        IReadOnlyList<string> allWorktreePaths,
        CancellationToken cancellationToken)
    {
        var kind = worktree is null ? LaneKind.Branch : LaneKind.Worktree;
        try
        {
            var committed = await gitReader.GetCommittedChangesAsync(repositoryPath, baseCommit, headCommit, cancellationToken);
            var (behind, ahead) = await gitReader.CountDivergenceAsync(repositoryPath, baseCommit, headCommit, cancellationToken);
            var uncommitted = worktree is null
                ? []
                : WithoutNestedWorktrees(
                    await gitReader.GetUncommittedChangesAsync(worktree.Path, cancellationToken),
                    worktree.Path,
                    allWorktreePaths);
            var files = LaneFileMerger.Merge(committed, uncommitted);
            var diffs = await ReadDiffsAsync(repositoryPath, baseCommit, headCommit, worktree, files, cancellationToken);

            return new Lane(
                laneId,
                laneName,
                kind,
                branch,
                worktree?.Path,
                worktree?.IsMain ?? false,
                headCommit,
                ahead,
                behind,
                uncommitted.Count > 0,
                [
                    .. files.Select(file => diffs.TryGetValue(file.Path, out var diff)
                        ? file with { Additions = diff.Additions, Deletions = diff.Deletions }
                        : file)
                ],
                null)
            {
                Diffs = diffs
            };
        }
        catch (GitCommandException exception)
        {
            return new Lane(
                laneId,
                laneName,
                kind,
                branch,
                worktree?.Path,
                worktree?.IsMain ?? false,
                headCommit,
                0,
                0,
                false,
                [],
                exception.Message);
        }
    }

    private async Task<Dictionary<string, GitFileDiff>> ReadDiffsAsync(
        string repositoryPath,
        string baseCommit,
        string headCommit,
        GitWorktree? worktree,
        IReadOnlyList<ChangedFile> files,
        CancellationToken cancellationToken)
    {
        if (files.Count == 0)
        {
            return new Dictionary<string, GitFileDiff>(StringComparer.Ordinal);
        }

        IReadOnlyList<GitFileDiff> parsed;
        if (worktree is null)
        {
            parsed = await gitReader.GetDiffAsync(repositoryPath, $"{baseCommit}...{headCommit}", cancellationToken);
        }
        else
        {
            var mergeBase = await gitReader.GetMergeBaseAsync(repositoryPath, baseCommit, headCommit, cancellationToken);
            parsed = await gitReader.GetDiffAsync(worktree.Path, mergeBase, cancellationToken);
        }

        var diffs = parsed
            .DistinctBy(diff => diff.Path, StringComparer.Ordinal)
            .ToDictionary(diff => diff.Path, StringComparer.Ordinal);
        if (worktree is not null)
        {
            foreach (var file in files.Where(file => file is { ChangeKind: FileChangeKind.Added, Uncommitted: true } && !diffs.ContainsKey(file.Path)))
            {
                if (await UntrackedDiffAsync(worktree.Path, file.Path, cancellationToken) is { } diff)
                {
                    diffs[file.Path] = diff;
                }
            }
        }

        return diffs;
    }

    private static async Task<GitFileDiff?> UntrackedDiffAsync(string worktreePath, string path, CancellationToken cancellationToken)
    {
        const long maximumBytes = 4 * 1024 * 1024;
        var fullPath = Path.Combine(worktreePath, path);
        var info = new FileInfo(fullPath);
        if (!info.Exists)
        {
            return null;
        }

        if (info.Length > maximumBytes)
        {
            return new GitFileDiff(path, 0, 0, [], true);
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        if (Array.IndexOf(bytes, (byte)0) >= 0)
        {
            return new GitFileDiff(path, 0, 0, [], true);
        }

        var lines = bytes.Count(value => value == (byte)'\n');
        if (bytes.Length > 0 && bytes[^1] != (byte)'\n')
        {
            lines++;
        }

        return new GitFileDiff(path, lines, 0, lines == 0 ? [] : [GitDiffParser.WholeFile(lines)], false);
    }

    private IReadOnlyList<GitFileChange> WithoutNestedWorktrees(
        IReadOnlyList<GitFileChange> changes,
        string worktreePath,
        IReadOnlyList<string> allWorktreePaths)
    {
        List<string> nestedPrefixes =
        [
            .. allWorktreePaths
                .Select(otherPath => pathRules.RelativeChildPath(otherPath, worktreePath))
                .OfType<string>()
                .Select(relativePath => relativePath + "/")
        ];

        return nestedPrefixes.Count == 0
            ? changes
            :
            [
                .. changes.Where(change => !nestedPrefixes.Any(prefix =>
                    (change.Path + "/").StartsWith(prefix, StringComparison.Ordinal)))
            ];
    }
}
