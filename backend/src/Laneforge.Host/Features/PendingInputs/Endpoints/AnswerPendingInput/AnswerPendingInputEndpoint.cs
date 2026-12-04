using Laneforge.Contracts.Features.PendingInputs.Endpoints.AnswerPendingInput;
using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.AnswerPendingInput;

internal sealed class AnswerPendingInputEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.PendingInputs.Answer,
                async (
                    [FromRoute] Guid pendingInputId,
                    [FromBody] AnswerPendingInputRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new AnswerPendingInputCommand(
                            pendingInputId,
                            request.Decision,
                            request.Message,
                            request.Answers ?? new Dictionary<string, string>(),
                            request.PlanMode),
                        cancellationToken)))
            .WithName("AnswerPendingInput")
            .WithTags("PendingInputs")
            .Produces<PendingInputContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
