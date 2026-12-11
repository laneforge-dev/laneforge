using Laneforge.Host.Features.Radar.Extensions;
using Laneforge.Core.CostAnalysis.Models;
using Laneforge.Core.Git;

namespace Laneforge.Host.Features.Costs.Services;

[ScopedService]
internal sealed class LaneYieldService(IGitRepositoryReader git, ILaneforgeDatabase database)
{
    public async Task<Dictionary<string, CostYieldKind>> ReadAsync(
        IReadOnlyList<StoredRepository> repositories,
        IReadOnlyCollection<CostLaneReference> costLanes,
        CancellationToken cancellationToken)
    {
        Dictionary<string, CostYieldKind> results = new(StringComparer.Ordinal);
        foreach (var group in costLanes.Where(lane => lane.Branch is not null).GroupBy(lane => lane.RepositoryId))
        {
            var repository = repositories.FirstOrDefault(candidate => candidate.Id == group.Key);
            if (repository is null || !Directory.Exists(repository.Path))
            {
                continue;
            }

            Dictionary<string, string> branches;
            try
            {
                branches = (await git.GetLocalBranchesAsync(repository.Path, cancellationToken))
                    .ToDictionary(branch => branch.Name, branch => branch.HeadCommit, StringComparer.Ordinal);
            }
            catch (Exception exception) when (exception is GitCommandException or DirectoryNotFoundException)
            {
                continue;
            }

            if (!branches.TryGetValue(repository.BaseBranch, out var baseCommit))
            {
                continue;
            }

            foreach (var lane in group)
            {
                try
                {
                    results[lane.Key] = await ClassifyAsync(
                        repository.Path,
                        lane,
                        baseCommit,
                        branches.GetValueOrDefault(lane.Branch!),
                        cancellationToken);
                }
                catch (Exception exception) when (exception is GitCommandException or DirectoryNotFoundException)
                {
                    results[lane.Key] = CostYieldKind.Ambiguous;
                }
            }
        }

        return results;
    }

    private async Task<CostYieldKind> ClassifyAsync(
        string repositoryPath,
        CostLaneReference lane,
        string baseCommit,
        string? currentHead,
        CancellationToken cancellationToken)
    {
        var storedLane = lane.StoredLane;
        var fork = storedLane?.ForkCommit;
        if (currentHead is not null)
        {
            fork ??= await git.FindBranchForkAsync(repositoryPath, lane.Branch!, cancellationToken);
            if (storedLane is not null && (currentHead != storedLane.LastHeadCommit || fork != storedLane.ForkCommit))
            {
                await database.RecordHeadAsync(storedLane with { ForkCommit = fork }, currentHead, cancellationToken);
            }
        }

        var head = currentHead ?? storedLane?.LastHeadCommit;
        if (head is null || fork is null)
        {
            return CostYieldKind.Ambiguous;
        }

        var branchRemoved = currentHead is null && storedLane is not null && !Directory.Exists(storedLane.WorktreePath);
        if (head == fork)
        {
            return branchRemoved ? CostYieldKind.Abandoned : CostYieldKind.Ambiguous;
        }

        var (_, laneCommits) = await git.CountDivergenceAsync(repositoryPath, fork, head, cancellationToken);
        if (laneCommits == 0)
        {
            return CostYieldKind.Ambiguous;
        }

        var (_, unmergedCommits) = await git.CountDivergenceAsync(repositoryPath, baseCommit, head, cancellationToken);
        if (unmergedCommits > 0 && storedLane?.MergedAt is not null)
        {
            return CostYieldKind.Productive;
        }

        if (unmergedCommits > 0)
        {
            return branchRemoved
                ? CostYieldKind.Abandoned
                : CostYieldKind.Ambiguous;
        }

        var targets = await git.GetRevertedCommitsAsync(repositoryPath, fork, baseCommit, cancellationToken);
        if (targets.Contains(head))
        {
            return laneCommits == 1 ? CostYieldKind.Reverted : CostYieldKind.Ambiguous;
        }

        foreach (var target in targets)
        {
            var parents = await git.GetCommitParentsAsync(repositoryPath, target, cancellationToken);
            if (parents is { Count: > 1 }
                && (await git.CountDivergenceAsync(repositoryPath, parents[0], head, cancellationToken)).Ahead > 0
                && (await git.CountDivergenceAsync(repositoryPath, target, head, cancellationToken)).Ahead == 0)
            {
                return CostYieldKind.Reverted;
            }
        }

        return CostYieldKind.Productive;
    }
}
