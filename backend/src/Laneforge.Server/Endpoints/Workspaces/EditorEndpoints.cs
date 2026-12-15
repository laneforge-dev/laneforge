using Laneforge.App.Workspaces.Editors.GetEditors;
using Laneforge.App.Workspaces.Editors.OpenLaneInEditor;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Workspaces;

internal static class EditorEndpoints
{
    public static IEndpointRouteBuilder MapEditorEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Settings.Editors, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetEditorsQuery(), cancellationToken))
            .WithName("GetEditors").WithTags("Editors").Produces<GetEditorsResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.LaneOpenInEditor, static async ([FromRoute] Guid repositoryId, [FromRoute] Guid laneId, [FromBody] OpenLaneInEditorRequest? request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new OpenLaneInEditorCommand(repositoryId, laneId, request?.Path), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("OpenLaneInEditor").WithTags("Editors").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        return app;
    }
}
