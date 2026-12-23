using Laneforge.App.Tasks.Agent;
using Laneforge.App.Tasks.Agent.Attach;
using Laneforge.App.Tasks.Agent.CheckItem;
using Laneforge.App.Tasks.Agent.Create;
using Laneforge.App.Tasks.Agent.Get;
using Laneforge.App.Tasks.Agent.Update;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Tasks.Requests;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Tasks;

internal static class AgentTaskEndpoints
{
    public static IEndpointRouteBuilder MapAgentTaskEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.AgentTask.Current, static async ([FromQuery] string? agentId, [FromQuery] string? sessionId, [FromQuery] string? cwd, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetAgentTaskQuery(new AgentCaller(agentId, sessionId, cwd)), cancellationToken))
            .WithName("GetAgentTask").WithTags("AgentTasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Cli);

        app.MapPatch(ApiRoutes.AgentTask.Current, static async ([FromQuery] string? agentId, [FromQuery] string? sessionId, [FromQuery] string? cwd, [FromBody] UpdateAgentTaskRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new UpdateAgentTaskCommand(new AgentCaller(agentId, sessionId, cwd), request.Revision, request.Title, request.Description), cancellationToken))
            .WithName("UpdateAgentTask").WithTags("AgentTasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Cli);

        app.MapPost(ApiRoutes.AgentTask.CheckItem, static async ([FromQuery] string? agentId, [FromQuery] string? sessionId, [FromQuery] string? cwd, [FromBody] CheckTaskItemRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CheckAgentTaskItemCommand(new AgentCaller(agentId, sessionId, cwd), request.Index, request.Checked), cancellationToken))
            .WithName("CheckAgentTaskItem").WithTags("AgentTasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Cli);

        app.MapPost(ApiRoutes.AgentTask.Collection, static async ([FromQuery] string? agentId, [FromQuery] string? sessionId, [FromQuery] string? cwd, [FromBody] CreateAgentTaskRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var task = await mediator.Send(new CreateAgentTaskCommand(new AgentCaller(agentId, sessionId, cwd), request.Title, request.Description, request.Priority, request.Labels), cancellationToken);
                    return TypedResults.Created(ApiRoutes.Tasks.ById.Replace("{taskId}", task.Id.ToString(), StringComparison.Ordinal), task);
                })
            .WithName("CreateAgentTask").WithTags("AgentTasks").Produces<TaskContract>(StatusCodes.Status201Created).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Cli);

        app.MapPost(ApiRoutes.AgentTask.Attachments, static async ([FromQuery] string? agentId, [FromQuery] string? sessionId, [FromQuery] string? cwd, [FromBody] AttachAgentTaskFileRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new AttachAgentTaskFileCommand(new AgentCaller(agentId, sessionId, cwd), request.Path, request.Inline), cancellationToken))
            .WithName("AttachAgentTaskFile").WithTags("AgentTasks").Produces<TaskContract>().ProducesStandardErrors(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound).RequireClient(ClientKind.Cli);

        return app;
    }
}
