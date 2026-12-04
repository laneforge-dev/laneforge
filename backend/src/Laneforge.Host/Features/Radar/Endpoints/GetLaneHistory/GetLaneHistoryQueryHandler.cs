using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneHistory;
using Laneforge.Core.Git;
using Laneforge.Core.Git.Models;
using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Extensions;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneHistory;

internal sealed class GetLaneHistoryQueryHandler(
    ILaneforgeDatabase database,
    ConflictRadarService radarService,
    LaneContentReader contentReader,
    IGitRepositoryReader gitReader) : IQueryHandler<GetLaneHistoryQuery, GetLaneHistoryResponse>
{
    private const int CommitLimit = 50;

    public async ValueTask<GetLaneHistoryResponse> Handle(GetLaneHistoryQuery query, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(query.RepositoryId, cancellationToken);
        var snapshot = await radarService.GetSnapshotAsync(repository.ToRadarRepository(), cancellationToken);
        if (snapshot.Error is { } radarError)
        {
            throw new RadarUnavailableException(radarError);
        }

        var lane = snapshot.GetLane(query.LaneId);
        try
        {
            var mergeBase = await contentReader.GetMergeBaseAsync(repository.Path, snapshot.BaseCommit, lane.HeadCommit, cancellationToken);
            var commits = await gitReader.GetCommitsAsync(repository.Path, mergeBase, lane.HeadCommit, CommitLimit, cancellationToken);
            var stashes = await gitReader.GetStashesAsync(repository.Path, cancellationToken);

            return new GetLaneHistoryResponse(
                repository.Id,
                lane.Id,
                [.. commits.Select(commit => new LaneCommitContract(
                    commit.Sha,
                    commit.Subject,
                    commit.Author,
                    commit.CommittedAt,
                    [.. commit.Files.Select(ToContract)]))],
                [.. lane.ChangedFiles
                    .Where(file => file.Uncommitted)
                    .Select(file => new HistoryFileContract(file.Path, file.ChangeKind))],
                [.. stashes
                    .Where(stash => lane.Branch is not null && string.Equals(stash.Branch, lane.Branch, StringComparison.Ordinal))
                    .Select(stash => new LaneStashContract(
                        stash.Reference,
                        stash.Sha,
                        stash.Message,
                        stash.CreatedAt,
                        [.. stash.Files.Select(ToContract)]))]);
        }
        catch (GitCommandException exception)
        {
            throw new RadarUnavailableException(exception.Message);
        }
    }

    private static HistoryFileContract ToContract(GitFileChange change) =>
        new(change.Path, change.ChangeKind.ToContract());
}
