using Laneforge.App.Workspaces.Lanes.Archive;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.App.Workspaces.Lanes.Deletions.Cancel;
using Laneforge.App.Workspaces.Lanes.Deletions.Preview;
using Laneforge.App.Workspaces.Lanes.Deletions.Request;
using Laneforge.App.Workspaces.Lanes.Files.GetLaneCommitFile;
using Laneforge.App.Workspaces.Lanes.Files.GetLaneDiff;
using Laneforge.App.Workspaces.Lanes.Files.GetLaneFile;
using Laneforge.App.Workspaces.Lanes.Files.GetLaneHistory;
using Laneforge.App.Workspaces.Lanes.Files.GetLaneStashFile;
using Laneforge.App.Workspaces.Lanes.List;
using Laneforge.App.Workspaces.Lanes.Rename;
using Laneforge.App.Workspaces.Lanes.Unarchive;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Workspaces;

internal static class LaneEndpoints
{
    public static IEndpointRouteBuilder MapLaneEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Repositories.Lanes, static async ([FromRoute] Guid repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetLanesQuery(repositoryId), cancellationToken))
            .WithName("GetLanes").WithTags("Lanes").Produces<IReadOnlyList<LaneContract>>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.Lanes, static async ([FromRoute] Guid repositoryId, [FromBody] CreateLaneRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var lane = await mediator.Send(new CreateLaneCommand(repositoryId, request.Name, request.BaseBranch, request.Branch), cancellationToken);
                    var location = ApiRoutes.Repositories.LaneById
                        .Replace("{repositoryId}", repositoryId.ToString(), StringComparison.Ordinal)
                        .Replace("{laneId}", lane.Id.ToString(), StringComparison.Ordinal);
                    return TypedResults.Created(location, lane);
                })
            .WithName("CreateLane").WithTags("Lanes").Produces<LaneContract>(StatusCodes.Status201Created).ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPatch(ApiRoutes.Repositories.LaneById, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromBody] RenameLaneRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RenameLaneCommand(repositoryId, laneId, request.Name), cancellationToken))
            .WithName("RenameLane").WithTags("Lanes").Produces<LaneContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneArchive, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ArchiveLaneCommand(repositoryId, laneId), cancellationToken))
            .WithName("ArchiveLane").WithTags("Lanes").Produces<LaneContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneUnarchive, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new UnarchiveLaneCommand(repositoryId, laneId), cancellationToken))
            .WithName("UnarchiveLane").WithTags("Lanes").Produces<LaneContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.LaneDiff, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetLaneDiffQuery(repositoryId, laneId), cancellationToken))
            .WithName("GetLaneDiff").WithTags("Lanes").Produces<GetLaneDiffResponse>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.LaneFile, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromQuery] string? path, [FromQuery] bool? uncommittedOnly, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetLaneFileQuery(repositoryId, laneId, path ?? string.Empty, uncommittedOnly ?? false), cancellationToken))
            .WithName("GetLaneFile").WithTags("Lanes").Produces<GetLaneFileResponse>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.LaneHistory, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetLaneHistoryQuery(repositoryId, laneId), cancellationToken))
            .WithName("GetLaneHistory").WithTags("Lanes").Produces<GetLaneHistoryResponse>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.LaneCommitFile, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromRoute] string sha, [FromQuery] string? path, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetLaneCommitFileQuery(repositoryId, laneId, sha, path ?? string.Empty), cancellationToken))
            .WithName("GetLaneCommitFile").WithTags("Lanes").Produces<LaneRevisionFileContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.LaneStashFile, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromRoute] string sha, [FromQuery] string? path, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetLaneStashFileQuery(repositoryId, laneId, sha, path ?? string.Empty), cancellationToken))
            .WithName("GetLaneStashFile").WithTags("Lanes").Produces<LaneRevisionFileContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.LaneDeletion, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new PreviewLaneDeletionQuery(repositoryId, laneId), cancellationToken))
            .WithName("PreviewLaneDeletion").WithTags("Lanes").Produces<LaneDeletionPreviewContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneDeletion, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromBody] RequestLaneDeletionRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RequestLaneDeletionCommand(repositoryId, laneId, request.Mode, request.RemoveWorktree, request.RemoveAgentFiles), cancellationToken))
            .WithName("RequestLaneDeletion").WithTags("Lanes").Produces<LaneDeletionResultContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapDelete(ApiRoutes.Repositories.LaneDeletion, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new CancelLaneDeletionCommand(repositoryId, laneId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("CancelLaneDeletion").WithTags("Lanes").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        return app;
    }
}
