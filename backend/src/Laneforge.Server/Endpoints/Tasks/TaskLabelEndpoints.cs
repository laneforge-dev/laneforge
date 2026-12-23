using Laneforge.App.Tasks.Labels.Create;
using Laneforge.App.Tasks.Labels.Delete;
using Laneforge.App.Tasks.Labels.List;
using Laneforge.App.Tasks.Labels.Update;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Tasks.Requests;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Tasks;

internal static class TaskLabelEndpoints
{
    public static IEndpointRouteBuilder MapTaskLabelEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Repositories.Labels, static async ([FromRoute] Guid repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetTaskLabelsQuery(repositoryId), cancellationToken))
            .WithName("GetTaskLabels").WithTags("Tasks").Produces<IReadOnlyList<TaskLabelContract>>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.Labels, static async ([FromRoute] Guid repositoryId, [FromBody] CreateTaskLabelRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var label = await mediator.Send(new CreateTaskLabelCommand(repositoryId, request.Name, request.Color), cancellationToken);
                    return TypedResults.Created(ApiRoutes.Labels.ById.Replace("{labelId}", label.Id.ToString(), StringComparison.Ordinal), label);
                })
            .WithName("CreateTaskLabel").WithTags("Tasks").Produces<TaskLabelContract>(StatusCodes.Status201Created).ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPatch(ApiRoutes.Labels.ById, static async ([FromRoute] Guid labelId, [FromBody] UpdateTaskLabelRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new UpdateTaskLabelCommand(labelId, request.Name, request.Color), cancellationToken))
            .WithName("UpdateTaskLabel").WithTags("Tasks").Produces<TaskLabelContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapDelete(ApiRoutes.Labels.ById, static async ([FromRoute] Guid labelId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new DeleteTaskLabelCommand(labelId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("DeleteTaskLabel").WithTags("Tasks").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        return app;
    }
}
