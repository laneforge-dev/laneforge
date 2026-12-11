using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;

namespace Laneforge.Host.Features.Agents.Endpoints.StartAgent;

internal sealed class StartAgentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Agents.Collection,
                async (
                    [FromBody] StartAgentRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    var session = await mediator.Send(
                        new StartAgentCommand(
                            request.Vendor,
                            request.RepositoryId,
                            request.LaneName,
                            request.Prompt ?? string.Empty,
                            request.Mode,
                            request.ConciseResponses,
                            request.CompactCommandOutput,
                            request.BaseBranch,
                            request.AttachmentIds ?? [],
                            request.ExistingLane ?? false),
                        cancellationToken);
                    return TypedResults.Created(ApiRoutes.Agents.ById.Replace("{agentId}", session.Id.ToString()), session);
                })
            .WithName("StartAgent")
            .WithTags("Agents")
            .Produces<AgentSessionContract>(StatusCodes.Status201Created)
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);
    }
}
