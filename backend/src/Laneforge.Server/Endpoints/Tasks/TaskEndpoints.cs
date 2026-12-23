using Laneforge.App.Tasks.Archive;
using Laneforge.App.Tasks.Attachments.Content;
using Laneforge.App.Tasks.Attachments.Delete;
using Laneforge.App.Tasks.Attachments.List;
using Laneforge.App.Tasks.Attachments.Upload;
using Laneforge.App.Tasks.CheckItem;
using Laneforge.App.Tasks.Create;
using Laneforge.App.Tasks.Delete;
using Laneforge.App.Tasks.EmptyTrash;
using Laneforge.App.Tasks.Purge;
using Laneforge.App.Tasks.Get;
using Laneforge.App.Tasks.Issues.Import;
using Laneforge.App.Tasks.Issues.Link;
using Laneforge.App.Tasks.Issues.List;
using Laneforge.App.Tasks.Issues.Refresh;
using Laneforge.App.Tasks.Issues.Repositories;
using Laneforge.App.Tasks.StartLane;
using Laneforge.App.Tasks.Lanes.Link;
using Laneforge.App.Tasks.Lanes.Unlink;
using Laneforge.App.Tasks.List;
using Laneforge.App.Tasks.ListArchived;
using Laneforge.App.Tasks.ListTrash;
using Laneforge.App.Tasks.Move;
using Laneforge.App.Tasks.Restore;
using Laneforge.App.Tasks.Unarchive;
using Laneforge.App.Tasks.Update;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Tasks.Requests;
using Laneforge.Contracts.Tasks.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Tasks;

internal static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Tasks.Collection, static async ([FromQuery] Guid? repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetTasksQuery(repositoryId), cancellationToken))
            .WithName("GetTasks").WithTags("Tasks").Produces<IReadOnlyList<TaskContract>>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Tasks.Archived, static async ([FromQuery] Guid? repositoryId, [FromQuery] string? cursor, [FromQuery] int? take, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetArchivedTasksQuery(repositoryId, cursor, take ?? DefaultTake), cancellationToken))
            .WithName("GetArchivedTasks").WithTags("Tasks").Produces<TaskPageResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Tasks.Trash, static async ([FromQuery] Guid? repositoryId, [FromQuery] string? cursor, [FromQuery] int? take, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetTrashedTasksQuery(repositoryId, cursor, take ?? DefaultTake), cancellationToken))
            .WithName("GetTrashedTasks").WithTags("Tasks").Produces<TaskPageResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapGet(GuidRoute(ApiRoutes.Tasks.ById), static async ([FromRoute] Guid taskId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetTaskQuery(taskId), cancellationToken))
            .WithName("GetTask").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Tasks.Collection, static async ([FromBody] CreateTaskRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var task = await mediator.Send(new CreateTaskCommand(request.RepositoryId, request.Title, request.Description, request.Status, request.Priority, request.Labels, request.Prefix), cancellationToken);
                    return TypedResults.Created(ApiRoutes.Tasks.ById.Replace("{taskId}", task.Id.ToString(), StringComparison.Ordinal), task);
                })
            .WithName("CreateTask").WithTags("Tasks").Produces<TaskContract>(StatusCodes.Status201Created).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPatch(GuidRoute(ApiRoutes.Tasks.ById), static async ([FromRoute] Guid taskId, [FromBody] UpdateTaskRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new UpdateTaskCommand(taskId, request.Revision, request.Title, request.Description, request.Priority, request.Labels), cancellationToken))
            .WithName("UpdateTask").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.Move), static async ([FromRoute] Guid taskId, [FromBody] MoveTaskRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new MoveTaskCommand(taskId, request.Revision, request.Status, request.AfterTaskId, request.BeforeTaskId), cancellationToken))
            .WithName("MoveTask").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.Archive), static async ([FromRoute] Guid taskId, [FromBody] TaskRevisionRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ArchiveTaskCommand(taskId, request.Revision), cancellationToken))
            .WithName("ArchiveTask").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.Unarchive), static async ([FromRoute] Guid taskId, [FromBody] TaskRevisionRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new UnarchiveTaskCommand(taskId, request.Revision), cancellationToken))
            .WithName("UnarchiveTask").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.Delete), static async ([FromRoute] Guid taskId, [FromBody] TaskRevisionRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new DeleteTaskCommand(taskId, request.Revision), cancellationToken))
            .WithName("DeleteTask").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.Restore), static async ([FromRoute] Guid taskId, [FromBody] TaskRevisionRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RestoreTaskCommand(taskId, request.Revision), cancellationToken))
            .WithName("RestoreTask").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapDelete(GuidRoute(ApiRoutes.Tasks.ById), static async ([FromRoute] Guid taskId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new PurgeTaskCommand(taskId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("PurgeTask").WithTags("Tasks").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapDelete(ApiRoutes.Tasks.Trash, static async ([FromQuery] Guid? repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new EmptyTaskTrashCommand(repositoryId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("EmptyTaskTrash").WithTags("Tasks").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.Lanes),static async ([FromRoute] Guid taskId, [FromBody] LinkTaskLaneRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new LinkTaskLaneCommand(taskId, request.LaneId), cancellationToken))
            .WithName("LinkTaskLane").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapDelete(GuidRoute(ApiRoutes.Tasks.LaneById), static async ([FromRoute] Guid taskId, [FromRoute] Guid laneId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new UnlinkTaskLaneCommand(taskId, laneId), cancellationToken))
            .WithName("UnlinkTaskLane").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.CheckItem), static async ([FromRoute] Guid taskId, [FromBody] CheckTaskItemRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CheckTaskItemCommand(taskId, request.Index, request.Checked), cancellationToken))
            .WithName("CheckTaskItem").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.StartLane), static async ([FromRoute] Guid taskId, [FromBody] StartTaskLaneRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(
                    new StartTaskLaneCommand(TaskIds(taskId, request.AdditionalTaskIds), request.Agent, request.Model, request.BranchName, request.Instructions, request.PermissionMode, request.Effort, request.LaneId, request.AttachmentIds, request.LaneName, request.BaseBranch, request.StartAgent),
                    cancellationToken))
            .WithName("StartTaskLane").WithTags("Tasks").Produces<StartTaskLaneResponse>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.RefreshFromIssue), static async ([FromRoute] Guid taskId, [FromBody] TaskRevisionRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RefreshTaskFromIssueCommand(taskId, request.Revision), cancellationToken))
            .WithName("RefreshTaskFromIssue").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.Issue), static async ([FromRoute] Guid taskId, [FromBody] LinkTaskIssueRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new LinkTaskIssueCommand(taskId, request.Number), cancellationToken))
            .WithName("LinkTaskIssue").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Tasks.IssueRepositories, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetIssueRepositoriesQuery(), cancellationToken))
            .WithName("GetIssueRepositories").WithTags("Tasks").Produces<IReadOnlyList<Guid>>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.Issues,static async ([FromRoute] Guid repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetRepositoryIssuesQuery(repositoryId), cancellationToken))
            .WithName("GetRepositoryIssues").WithTags("Tasks").Produces<IReadOnlyList<GitHubIssueContract>>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.IssuesImport, static async ([FromRoute] Guid repositoryId, [FromBody] ImportIssuesRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ImportIssuesCommand(repositoryId, request.Numbers), cancellationToken))
            .WithName("ImportRepositoryIssues").WithTags("Tasks").Produces<IReadOnlyList<TaskContract>>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable).RequireClient(ClientKind.Ui);

        app.MapGet(GuidRoute(ApiRoutes.Tasks.Attachments), static async ([FromRoute] Guid taskId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetTaskAttachmentsQuery(taskId), cancellationToken))
            .WithName("GetTaskAttachments").WithTags("Tasks").Produces<IReadOnlyList<TaskAttachmentContract>>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(GuidRoute(ApiRoutes.Tasks.Attachments), static async ([FromRoute] Guid taskId, HttpRequest request, [FromQuery] string? name, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
                    {
                        bodySize.MaxRequestBodySize = UploadTaskAttachmentCommand.MaxFileBytes + 1;
                    }

                    var uploaded = await mediator.Send(new UploadTaskAttachmentCommand(taskId, name, request.ContentType, request.ContentLength, request.Body), cancellationToken);
                    return TypedResults.Created(
                        ApiRoutes.Tasks.AttachmentById.Replace("{taskId}", taskId.ToString(), StringComparison.Ordinal).Replace("{attachmentId}", uploaded.Attachment.Id.ToString(), StringComparison.Ordinal),
                        uploaded);
                })
            .WithName("UploadTaskAttachment").WithTags("Tasks").Produces<UploadTaskAttachmentResponse>(StatusCodes.Status201Created).ProducesStandardErrors(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(GuidRoute(ApiRoutes.Tasks.AttachmentContent), static async ([FromRoute] Guid taskId, [FromRoute] Guid attachmentId, HttpResponse response, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var attachment = await mediator.Send(new GetTaskAttachmentContentQuery(taskId, attachmentId), cancellationToken);
                    response.Headers.XContentTypeOptions = "nosniff";
                    response.Headers.ContentSecurityPolicy = AttachmentContentSecurityPolicy;
                    return TypedResults.Stream(attachment.Content, attachment.IsImage ? attachment.MediaType : OctetStream, attachment.Name, enableRangeProcessing: true);
                })
            .WithName("GetTaskAttachmentContent").WithTags("Tasks").Produces(StatusCodes.Status200OK).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapDelete(GuidRoute(ApiRoutes.Tasks.AttachmentById), static async ([FromRoute] Guid taskId, [FromRoute] Guid attachmentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new DeleteTaskAttachmentCommand(taskId, attachmentId), cancellationToken))
            .WithName("DeleteTaskAttachment").WithTags("Tasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        return app;
    }

    private const int DefaultTake = 50;
    private const string OctetStream = "application/octet-stream";
    private const string AttachmentContentSecurityPolicy = "default-src 'none'; sandbox";

    private static string GuidRoute(string template) => template
        .Replace("{taskId}", "{taskId:guid}", StringComparison.Ordinal)
        .Replace("{laneId}", "{laneId:guid}", StringComparison.Ordinal)
        .Replace("{attachmentId}", "{attachmentId:guid}", StringComparison.Ordinal);

    private static List<Guid> TaskIds(Guid taskId, IReadOnlyList<Guid>? additionalTaskIds)
    {
        var taskIds = new List<Guid>(1 + (additionalTaskIds?.Count ?? 0)) { taskId };
        foreach (var additional in additionalTaskIds ?? [])
        {
            if (!taskIds.Contains(additional))
            {
                taskIds.Add(additional);
            }
        }

        return taskIds;
    }
}
