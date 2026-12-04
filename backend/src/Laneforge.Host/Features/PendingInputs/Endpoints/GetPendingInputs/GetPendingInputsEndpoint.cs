using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.GetPendingInputs;

internal sealed class GetPendingInputsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.PendingInputs.Collection,
                async (
                    [FromQuery] string? state,
                    [FromQuery] int? limit,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetPendingInputsQuery(ParseState(state), limit ?? GetPendingInputsQueryValidator.DefaultLimit),
                        cancellationToken)))
            .WithName("GetPendingInputs")
            .WithTags("PendingInputs")
            .Produces<IReadOnlyList<PendingInputContract>>()
            .ProducesStandardErrors();
    }

    private static PendingInputStateContract ParseState(string? state) => state?.ToLowerInvariant() switch
    {
        null or "" or "open" => PendingInputStateContract.Open,
        "resolved" => PendingInputStateContract.Resolved,
        _ => (PendingInputStateContract)(-1)
    };
}
