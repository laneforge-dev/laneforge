using Laneforge.App.Settings.Get;
using Laneforge.App.Settings.Update;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Contracts.Settings.Requests;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Settings;

internal static class SettingsEndpoints
{
    public static IEndpointRouteBuilder MapSettingsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiRoutes.Settings.Root, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetSettingsQuery(), cancellationToken))
            .WithName("GetSettings").WithTags("Settings").Produces<SettingsContract>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        endpoints.MapPut(ApiRoutes.Settings.Root, static async ([FromBody] UpdateSettingsRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(
                    new UpdateSettingsCommand(
                        request.DefaultMode,
                        request.PreferredAgent,
                        request.ConciseResponses,
                        request.CompactCommandOutput,
                        request.Editor,
                        request.DiscoverSessions,
                        request.Agents),
                    cancellationToken))
            .WithName("UpdateSettings").WithTags("Settings").Produces<SettingsContract>().ProducesStandardErrors(StatusCodes.Status400BadRequest).RequireClient(ClientKind.Ui);

        return endpoints;
    }
}
