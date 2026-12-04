using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.DismissPendingInput;

internal sealed class DismissPendingInputEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.PendingInputs.Dismiss,
                async (
                    [FromRoute] Guid pendingInputId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new DismissPendingInputCommand(pendingInputId), cancellationToken)))
            .WithName("DismissPendingInput")
            .WithTags("PendingInputs")
            .Produces<PendingInputContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
