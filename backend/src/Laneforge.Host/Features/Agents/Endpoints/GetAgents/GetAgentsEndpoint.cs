namespace Laneforge.Host.Features.Agents.Endpoints.GetAgents;

internal sealed class GetAgentsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Agents.Collection,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetAgentsQuery(), cancellationToken)))
            .WithName("GetAgents")
            .WithTags("Agents")
            .Produces<IReadOnlyList<AgentSessionContract>>()
            .ProducesStandardErrors();
    }
}
