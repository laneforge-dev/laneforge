namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentEvents;

internal sealed class GetAgentEventsEndpoint : IEndpoint
{
    private const int DefaultLimit = 500;

    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Agents.Events,
                async (
                    [FromRoute] Guid agentId,
                    [FromQuery] long? after,
                    [FromQuery] long? before,
                    [FromQuery] int? limit,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetAgentEventsQuery(agentId, after, before, limit ?? DefaultLimit),
                        cancellationToken)))
            .WithName("GetAgentEvents")
            .WithTags("Agents")
            .Produces<IReadOnlyList<AgentEventContract>>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
