using Laneforge.Contracts.Features.LaneGit.Endpoints.OpenLaneInEditor;

namespace Laneforge.Host.Features.LaneGit.Endpoints.OpenLaneInEditor;

internal sealed class OpenLaneInEditorEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Repositories.LaneOpenInEditor,
                async (
                    [FromRoute] Guid repositoryId,
                    [FromRoute] string laneId,
                    [FromBody] OpenLaneInEditorRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(
                        new OpenLaneInEditorCommand(repositoryId, Uri.UnescapeDataString(laneId), request.Path),
                        cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("OpenLaneInEditor")
            .WithTags("LaneGit")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status424FailedDependency);
    }
}
