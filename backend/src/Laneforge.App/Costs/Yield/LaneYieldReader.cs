using System.Collections.Concurrent;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.Common.Abstraction.Errors;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Repositories;

namespace Laneforge.App.Costs.Yield;

[ScopedService]
internal sealed class LaneYieldReader(IGit git, IRuntimeCaches caches)
{
    public const int Parallelism = 3;

    public async Task<IReadOnlyDictionary<Guid, LaneYieldContract>> ReadAsync(IReadOnlyList<CostLane> lanes, CancellationToken cancellationToken)
    {
        var results = new ConcurrentDictionary<Guid, LaneYieldContract>();
        foreach (var group in lanes.GroupBy(lane => lane.RepositoryId))
        {
            var first = group.First();
            var repository = git.In(first.RepositoryPath);
            Dictionary<string, string> heads;
            try
            {
                var branches = await repository.Branch.ListAsync(cancellationToken);
                heads = new Dictionary<string, string>(branches.Count, StringComparer.Ordinal);
                foreach (var branch in branches)
                {
                    heads[branch.Name] = branch.HeadCommit;
                }
            }
            catch (Exception exception) when (IsGitFailure(exception))
            {
                MarkAmbiguous(group, results);
                continue;
            }

            if (!heads.TryGetValue(first.BaseBranch, out var baseHead))
            {
                MarkAmbiguous(group, results);
                continue;
            }

            await Parallel.ForEachAsync(
                group,
                new ParallelOptions { MaxDegreeOfParallelism = Parallelism, CancellationToken = cancellationToken },
                async (lane, token) => results[lane.LaneId] = await ReadLaneAsync(repository, lane, heads, baseHead, token));
        }

        return results;
    }

    private async Task<LaneYieldContract> ReadLaneAsync(IGitRepository repository, CostLane lane, Dictionary<string, string> heads, string baseHead, CancellationToken cancellationToken)
    {
        if (lane.Kind != LaneKind.Branch || lane.Branch is not { } branch)
        {
            return LaneYieldContract.Ambiguous;
        }

        try
        {
            var currentHead = heads.GetValueOrDefault(branch);
            var fork = lane.ForkCommit;
            if (currentHead is not null && fork is null)
            {
                fork = await repository.Branch.ForkPointAsync(branch, cancellationToken);
            }

            var head = currentHead ?? lane.LastHeadCommit;
            if (head is null || fork is null)
            {
                return LaneYieldContract.Ambiguous;
            }

            var branchRemoved = currentHead is null && lane.Deleted;
            var key = new LaneYieldKey(lane.LaneId, head, baseHead, fork, branchRemoved);
            return await caches.GetOrCreateAsync(key, new LaneYieldRequest(repository, lane, baseHead, head, fork), ClassifyAsync, cancellationToken);
        }
        catch (Exception exception) when (IsGitFailure(exception))
        {
            return LaneYieldContract.Ambiguous;
        }
    }

    private static async Task<LaneYieldContract> ClassifyAsync(LaneYieldKey key, LaneYieldRequest request, CancellationToken cancellationToken) =>
        LaneYieldClassifier.Classify(await ReadFactsAsync(key, request, cancellationToken));

    private static async Task<LaneYieldFacts> ReadFactsAsync(LaneYieldKey key, LaneYieldRequest request, CancellationToken cancellationToken)
    {
        var repository = request.Repository;
        var merged = request.Lane.MergedAt is not null;
        if (request.Head == request.Fork)
        {
            return new LaneYieldFacts(0, 0, false, false, key.BranchRemoved, merged);
        }

        var laneCommits = (await repository.DivergenceAsync(request.Fork, request.Head, cancellationToken)).Ahead;
        if (laneCommits == 0)
        {
            return new LaneYieldFacts(0, 0, false, false, false, merged);
        }

        var unmerged = (await repository.DivergenceAsync(request.BaseHead, request.Head, cancellationToken)).Ahead;
        if (unmerged > 0)
        {
            return new LaneYieldFacts(laneCommits, unmerged, false, false, key.BranchRemoved, merged);
        }

        var reverted = await repository.RevertedCommitsAsync(request.Fork, request.BaseHead, cancellationToken);
        if (reverted.Contains(request.Head, StringComparer.Ordinal))
        {
            return new LaneYieldFacts(laneCommits, 0, true, false, key.BranchRemoved, merged);
        }

        foreach (var target in reverted)
        {
            var parents = await repository.ParentsAsync(target, cancellationToken);
            if (parents is { Count: > 1 }
                && (await repository.DivergenceAsync(parents[0], request.Head, cancellationToken)).Ahead > 0
                && (await repository.DivergenceAsync(target, request.Head, cancellationToken)).Ahead == 0)
            {
                return new LaneYieldFacts(laneCommits, 0, false, true, key.BranchRemoved, merged);
            }
        }

        return new LaneYieldFacts(laneCommits, 0, false, false, key.BranchRemoved, merged);
    }

    private static void MarkAmbiguous(IEnumerable<CostLane> lanes, ConcurrentDictionary<Guid, LaneYieldContract> results)
    {
        foreach (var lane in lanes)
        {
            results[lane.LaneId] = LaneYieldContract.Ambiguous;
        }
    }

    private static bool IsGitFailure(Exception exception) => exception is ILaneforgeException or DirectoryNotFoundException;
}
