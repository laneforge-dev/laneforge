using Laneforge.Contracts.Features.Agents.Endpoints.SendAgentMessage;

namespace Laneforge.Host.Features.Agents.Endpoints.SendAgentMessage;

internal sealed class SendAgentMessageEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.Messages,
                async (
                    [FromRoute] Guid agentId,
                    [FromBody] SendAgentMessageRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Accepted(
                        ApiRoutes.Agents.Events.Replace("{agentId}", agentId.ToString()),
                        await mediator.Send(
                            new SendAgentMessageCommand(agentId, request.Prompt ?? string.Empty, request.AttachmentIds ?? []),
                            cancellationToken)))
            .WithName("SendAgentMessage")
            .WithTags("Agents")
            .Produces<AgentSessionContract>(StatusCodes.Status202Accepted)
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
