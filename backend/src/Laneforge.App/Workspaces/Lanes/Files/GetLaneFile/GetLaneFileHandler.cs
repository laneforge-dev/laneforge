using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneFile;

internal sealed class GetLaneFileHandler(LaneFileTargets targets, LaneContentReader reader, IGit git) : IQueryHandler<GetLaneFileQuery, GetLaneFileResponse>
{
    private const string Head = "HEAD";

    public async ValueTask<GetLaneFileResponse> Handle(GetLaneFileQuery query, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var repositoryPath = target.Repository.Path;
        var compared = query.UncommittedOnly
            ? await CurrentHeadAsync(target, cancellationToken)
            : await targets.MergeBaseAsync(target, cancellationToken);
        var original = compared.Length == 0 ? null : await reader.ReadCommitAsync(repositoryPath, compared, query.Path, cancellationToken);
        var modified = target.Lane.WorktreePath is { } worktreePath
            ? await reader.ReadWorktreeAsync(worktreePath, query.Path, cancellationToken)
            : await reader.ReadCommitAsync(repositoryPath, target.HeadCommit, query.Path, cancellationToken);
        if (original is null && modified is null)
        {
            throw new LaneFileNotFoundException(target.Lane.Id, query.Path);
        }

        var view = LaneFileContent.Classify(original, modified);
        return new GetLaneFileResponse(target.Repository.Id, target.Lane.Id, query.Path, compared, view.Original, view.Modified, view.IsBinary, view.IsTooLarge);
    }

    private async Task<string> CurrentHeadAsync(LaneFileTarget target, CancellationToken cancellationToken)
    {
        if (target.Lane is { Kind: LaneKind.Branch, Branch: { } branch })
        {
            return await git.In(target.Repository.Path).Branch.HeadAsync(branch, cancellationToken) ?? target.HeadCommit;
        }

        return target.Lane.WorktreePath is { } worktreePath
            ? await git.In(worktreePath).RevParseAsync(Head, cancellationToken) ?? target.HeadCommit
            : target.HeadCommit;
    }
}
