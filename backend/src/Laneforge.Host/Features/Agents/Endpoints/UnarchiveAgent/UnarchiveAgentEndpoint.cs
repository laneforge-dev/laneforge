namespace Laneforge.Host.Features.Agents.Endpoints.UnarchiveAgent;

internal sealed class UnarchiveAgentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.Unarchive,
                async (
                    [FromRoute] Guid agentId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new UnarchiveAgentCommand(agentId), cancellationToken)))
            .WithName("UnarchiveAgent")
            .WithTags("Agents")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
