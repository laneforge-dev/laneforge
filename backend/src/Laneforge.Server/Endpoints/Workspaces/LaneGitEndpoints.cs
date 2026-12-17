using Laneforge.App.Workspaces.LaneGit.Abort;
using Laneforge.App.Workspaces.LaneGit.Commit;
using Laneforge.App.Workspaces.LaneGit.Discard;
using Laneforge.App.Workspaces.LaneGit.MergeLocally;
using Laneforge.App.Workspaces.LaneGit.Pull;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Create;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Get;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Merge;
using Laneforge.App.Workspaces.LaneGit.Push;
using Laneforge.App.Workspaces.LaneGit.Status;
using Laneforge.App.Workspaces.LaneGit.UpdateFromBase;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Workspaces;

internal static class LaneGitEndpoints
{
    public static IEndpointRouteBuilder MapLaneGitEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Repositories.LaneGit, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetLaneGitStatusQuery(repositoryId, laneId), cancellationToken))
            .WithName("GetLaneGitStatus").WithTags("LaneGit").Produces<LaneGitStatusContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneGitCommit, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromBody] CommitLaneChangesRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CommitLaneChangesCommand(repositoryId, laneId, request.Message ?? string.Empty, request.Paths ?? []), cancellationToken))
            .WithName("CommitLaneChanges").WithTags("LaneGit").Produces<LaneGitResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneGitDiscard, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromBody] DiscardLaneChangesRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new DiscardLaneChangesCommand(repositoryId, laneId, request.Paths ?? []), cancellationToken))
            .WithName("DiscardLaneChanges").WithTags("LaneGit").Produces<LaneGitResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneGitPush, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new PushLaneCommand(repositoryId, laneId), cancellationToken))
            .WithName("PushLane").WithTags("LaneGit").Produces<LaneGitResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneGitPull, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new PullLaneCommand(repositoryId, laneId), cancellationToken))
            .WithName("PullLane").WithTags("LaneGit").Produces<LaneGitResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneGitUpdate, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new UpdateLaneFromBaseCommand(repositoryId, laneId), cancellationToken))
            .WithName("UpdateLaneFromBase").WithTags("LaneGit").Produces<LaneGitResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneGitMergeAbort, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new AbortLaneOperationCommand(repositoryId, laneId), cancellationToken))
            .WithName("AbortLaneOperation").WithTags("LaneGit").Produces<LaneGitResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneGitMergeLocally, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new MergeLaneLocallyCommand(repositoryId, laneId), cancellationToken))
            .WithName("MergeLaneLocally").WithTags("LaneGit").Produces<LaneGitResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.LanePullRequest, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetLanePullRequestQuery(repositoryId, laneId), cancellationToken))
            .WithName("GetLanePullRequest").WithTags("LaneGit").Produces<LanePullRequestStatusContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LanePullRequest, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromBody] CreatePullRequestRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CreatePullRequestCommand(repositoryId, laneId, request.Title, request.Body, request.Draft, request.Confirmed), cancellationToken))
            .WithName("CreatePullRequest").WithTags("LaneGit").Produces<CreatePullRequestResponse>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LanePullRequestMerge, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromBody] MergePullRequestRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new MergePullRequestCommand(repositoryId, laneId, request.Method, request.DeleteBranch), cancellationToken))
            .WithName("MergePullRequest").WithTags("LaneGit").Produces<LaneGitResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        return app;
    }
}
