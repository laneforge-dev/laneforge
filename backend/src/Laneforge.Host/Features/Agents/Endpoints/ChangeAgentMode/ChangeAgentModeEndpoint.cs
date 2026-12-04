using Laneforge.Contracts.Features.Agents.Endpoints.ChangeAgentMode;

namespace Laneforge.Host.Features.Agents.Endpoints.ChangeAgentMode;

internal sealed class ChangeAgentModeEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.Mode,
                async (
                    [FromRoute] Guid agentId,
                    [FromBody] ChangeAgentModeRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ChangeAgentModeCommand(agentId, request.Mode), cancellationToken)))
            .WithName("ChangeAgentMode")
            .WithTags("Agents")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
