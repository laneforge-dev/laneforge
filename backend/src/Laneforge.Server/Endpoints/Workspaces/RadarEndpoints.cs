using Laneforge.App.Workspaces.Radar.Get;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Workspaces;

internal static class RadarEndpoints
{
    public static IEndpointRouteBuilder MapRadarEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Repositories.Radar, static async ([FromRoute] Guid repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetRadarQuery(repositoryId), cancellationToken))
            .WithName("GetRadar").WithTags("Radar").Produces<RadarSnapshotContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        return app;
    }
}
