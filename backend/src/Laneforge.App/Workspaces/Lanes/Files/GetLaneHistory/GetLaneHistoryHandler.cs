using Laneforge.App.Mappers;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Status;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneHistory;

internal sealed class GetLaneHistoryHandler(LaneFileTargets targets, IRuntimeCaches caches, IGit git) : IQueryHandler<GetLaneHistoryQuery, GetLaneHistoryResponse>
{
    private const int CommitLimit = 50;

    public async ValueTask<GetLaneHistoryResponse> Handle(GetLaneHistoryQuery query, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var mergeBase = await targets.MergeBaseAsync(target, cancellationToken);
        var repo = git.In(target.Repository.Path);
        var key = new LaneHistoryKey(mergeBase, target.HeadCommit);
        if (!caches.TryGet<LaneHistoryKey, IReadOnlyList<GitCommit>>(key, out var commits))
        {
            commits = string.Equals(mergeBase, target.HeadCommit, StringComparison.Ordinal)
                ? []
                : await repo.LogAsync(new GitLogRange(mergeBase.Length == 0 ? target.BaseCommit : mergeBase, target.HeadCommit, CommitLimit + 1), cancellationToken);
            caches.Set(key, commits);
        }

        var branch = target.Lane.Branch ?? target.BaseBranch;
        var stashes = new List<LaneStashContract>();
        foreach (var stash in await repo.Stash.ListAsync(includeFiles: true, cancellationToken))
        {
            if (string.Equals(stash.Branch, branch, StringComparison.Ordinal))
            {
                stashes.Add(new LaneStashContract(stash.Reference, stash.Commit, stash.Message, stash.CreatedAt, ToContracts(stash.Files)));
            }
        }

        var uncommitted = new List<HistoryFileContract>();
        if (target.Changes is { } changes)
        {
            foreach (var file in changes.Files)
            {
                if (file.Uncommitted)
                {
                    uncommitted.Add(new HistoryFileContract(file.Path, Mapper.Map(file.Kind)));
                }
            }
        }

        var commitContracts = new LaneCommitContract[Math.Min(commits.Count, CommitLimit)];
        for (var index = 0; index < commitContracts.Length; index++)
        {
            var commit = commits[index];
            commitContracts[index] = new LaneCommitContract(commit.Sha, commit.Subject, commit.Author, commit.CommittedAt, ToContracts(commit.Files));
        }

        return new GetLaneHistoryResponse(target.Repository.Id, target.Lane.Id, commitContracts, uncommitted, stashes, commits.Count > CommitLimit);
    }

    private static IReadOnlyList<HistoryFileContract> ToContracts(IReadOnlyList<GitFileChange> files)
    {
        var result = new HistoryFileContract[files.Count];
        for (var index = 0; index < files.Count; index++)
        {
            result[index] = new HistoryFileContract(files[index].Path, Mapper.Map(files[index].Kind));
        }

        return result;
    }
}
