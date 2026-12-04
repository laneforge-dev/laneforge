using Laneforge.Contracts.Features.Agents.Endpoints.ContinueAgent;

namespace Laneforge.Host.Features.Agents.Endpoints.ContinueAgent;

internal sealed class ContinueAgentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.Continue,
                async (
                    [FromRoute] Guid agentId,
                    [FromBody] ContinueAgentRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ContinueAgentCommand(agentId, request.TerminalClosed), cancellationToken)))
            .WithName("ContinueAgent")
            .WithTags("Agents")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
