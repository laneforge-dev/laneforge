using Laneforge.Contracts.Features.LaneDeletions.Models;

namespace Laneforge.Host.Features.LaneDeletions.Endpoints.GetLaneDeletion;

internal sealed class GetLaneDeletionEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Repositories.LaneDeletion,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetLaneDeletionQuery(repositoryId, Uri.UnescapeDataString(laneId)),
                        cancellationToken)))
            .WithName("GetLaneDeletion")
            .WithTags("LaneDeletion")
            .Produces<LaneDeletionPreviewContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
