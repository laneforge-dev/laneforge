using Laneforge.Contracts.Features.Radar.Models;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneCommitFile;

internal sealed class GetLaneCommitFileEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.LaneCommitFile,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromRoute] string sha,
                    [FromQuery] string? path,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetLaneCommitFileQuery(repositoryId, Uri.UnescapeDataString(laneId), sha, path ?? string.Empty),
                        cancellationToken)))
            .WithName("GetLaneCommitFile")
            .WithTags("Radar")
            .Produces<LaneRevisionFileContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
