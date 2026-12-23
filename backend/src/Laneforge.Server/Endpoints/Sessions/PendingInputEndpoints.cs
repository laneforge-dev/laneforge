using Laneforge.App.Sessions.PendingInputs.Answer;
using Laneforge.App.Sessions.PendingInputs.Dismiss;
using Laneforge.App.Sessions.PendingInputs.List;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Requests;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Sessions;

internal static class PendingInputEndpoints
{
    private const int DefaultLimit = 20;

    public static IEndpointRouteBuilder MapPendingInputEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.PendingInputs.Collection, static async ([FromQuery] string? state, [FromQuery] Guid? laneId, [FromQuery] int? limit, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetPendingInputsQuery(ParseState(state), laneId, limit ?? DefaultLimit), cancellationToken))
            .WithName("GetPendingInputs").WithTags("PendingInputs").Produces<IReadOnlyList<PendingInputContract>>()
            .ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.PendingInputs.Answer, static async ([FromRoute] Guid pendingInputId, [FromBody] AnswerPendingInputRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(
                    new AnswerPendingInputCommand(pendingInputId, request.Decision, request.Message, request.Answers ?? new Dictionary<string, string>(StringComparer.Ordinal), request.PlanMode),
                    cancellationToken))
            .WithName("AnswerPendingInput").WithTags("PendingInputs").Produces<PendingInputContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.PendingInputs.Dismiss, static async ([FromRoute] Guid pendingInputId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new DismissPendingInputCommand(pendingInputId), cancellationToken))
            .WithName("DismissPendingInput").WithTags("PendingInputs").Produces<PendingInputContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);
        return app;
    }

    private static PendingInputStateContract ParseState(string? state) => state?.ToLowerInvariant() switch
    {
        null or "" or "open" => PendingInputStateContract.Open,
        "resolved" => PendingInputStateContract.Resolved,
        _ => (PendingInputStateContract)(-1)
    };
}
