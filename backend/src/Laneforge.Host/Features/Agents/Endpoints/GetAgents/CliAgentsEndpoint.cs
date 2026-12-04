namespace Laneforge.Host.Features.Agents.Endpoints.GetAgents;

internal sealed class CliAgentsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Hooks.CliAgents,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetAgentsQuery(), cancellationToken)))
            .WithName("GetCliAgents")
            .WithTags("Hooks")
            .Produces<IReadOnlyList<AgentSessionContract>>()
            .ProducesStandardErrors();
    }
}
