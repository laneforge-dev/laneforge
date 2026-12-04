namespace Laneforge.Host.Features.Agents.Endpoints.ClearAgent;

internal sealed class ClearAgentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.Clear,
                async (
                    [FromRoute] Guid agentId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ClearAgentCommand(agentId), cancellationToken)))
            .WithName("ClearAgent")
            .WithTags("Agents")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
