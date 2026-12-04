namespace Laneforge.Host.Features.Agents.Endpoints.ArchiveAgent;

internal sealed class ArchiveAgentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.Archive,
                async (
                    [FromRoute] Guid agentId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ArchiveAgentCommand(agentId), cancellationToken)))
            .WithName("ArchiveAgent")
            .WithTags("Agents")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
