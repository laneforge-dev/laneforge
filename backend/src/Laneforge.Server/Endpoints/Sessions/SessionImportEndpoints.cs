using Laneforge.App.Sessions.Observed.Details;
using Laneforge.App.Sessions.Observed.Import;
using Laneforge.App.Sessions.Observed.Scan;
using Laneforge.Contracts.Sessions.Requests;
using Laneforge.Contracts.Sessions.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Sessions;

internal static class SessionImportEndpoints
{
    public static IEndpointRouteBuilder MapSessionImportEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.SessionImports.Collection, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ScanSessionsQuery(), cancellationToken))
            .WithName("ScanSessions").WithTags("SessionImports").Produces<ScanSessionsResponse>()
            .ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.SessionImports.Collection, static async ([FromBody] ImportSessionsRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ImportSessionsCommand(request.Sessions ?? []), cancellationToken))
            .WithName("ImportSessions").WithTags("SessionImports").Produces<ImportSessionsResponse>()
            .ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.SessionImports.DetailsByAgent, static async ([FromRoute] string agentId, [FromRoute] string externalSessionId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetSessionImportDetailsQuery(agentId, externalSessionId), cancellationToken))
            .WithName("GetSessionImportDetails").WithTags("SessionImports").Produces<GetSessionImportDetailsResponse>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);
        return app;
    }
}
