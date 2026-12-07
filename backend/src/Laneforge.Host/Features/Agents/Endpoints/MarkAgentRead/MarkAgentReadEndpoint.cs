namespace Laneforge.Host.Features.Agents.Endpoints.MarkAgentRead;

internal sealed class MarkAgentReadEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.Read,
                async (
                    [FromRoute] Guid agentId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new MarkAgentReadCommand(agentId), cancellationToken)))
            .WithName("MarkAgentRead")
            .WithTags("Agents")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
