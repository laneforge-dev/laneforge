namespace Laneforge.Host.Features.Agents.Endpoints.GetAgent;

internal sealed class GetAgentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Agents.ById,
                async (
                    [FromRoute] Guid agentId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetAgentQuery(agentId), cancellationToken)))
            .WithName("GetAgent")
            .WithTags("Agents")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
