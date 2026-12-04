namespace Laneforge.Host.Features.Agents.Endpoints.CancelAgentMessage;

internal sealed class CancelAgentMessageEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapDelete(
                ApiRoutes.Agents.QueuedMessage,
                async (
                    [FromRoute] Guid agentId,
                    [FromRoute] Guid messageId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new CancelAgentMessageCommand(agentId, messageId), cancellationToken)))
            .WithName("CancelAgentMessage")
            .WithTags("Agents")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
