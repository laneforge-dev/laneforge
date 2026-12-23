using Laneforge.App.Costs.LaneTokens;
using Laneforge.App.Costs.UsageLimits.Get;
using Laneforge.App.Costs.UsageLimits.Refresh;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Costs.Responses;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Costs;

internal static class CostEndpoints
{
    public static IEndpointRouteBuilder MapCostEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiRoutes.Costs.Lanes, static async (
                    [FromQuery] DateTimeOffset? from,
                    [FromQuery] DateTimeOffset? to,
                    [FromQuery] string? agent,
                    [FromQuery] Guid? repositoryId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                await mediator.Send(new GetLaneTokensQuery(from, to, string.IsNullOrEmpty(agent) ? null : agent, repositoryId), cancellationToken))
            .WithName("GetLaneTokens").WithTags("Costs").Produces<GetLaneTokensResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        endpoints.MapGet(ApiRoutes.UsageLimits.Collection, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetUsageLimitsQuery(), cancellationToken))
            .WithName("GetUsageLimits").WithTags("UsageLimits").Produces<GetUsageLimitsResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        endpoints.MapPost(ApiRoutes.UsageLimits.Refresh, static async ([FromQuery] string? agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RefreshUsageLimitsCommand(string.IsNullOrEmpty(agentId) ? null : agentId), cancellationToken))
            .WithName("RefreshUsageLimits").WithTags("UsageLimits").Produces<GetUsageLimitsResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        return endpoints;
    }
}
