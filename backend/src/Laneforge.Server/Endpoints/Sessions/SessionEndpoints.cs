using Laneforge.App.Sessions.Archive;
using Laneforge.App.Sessions.ChangeMode;
using Laneforge.App.Sessions.ChangeModel;
using Laneforge.App.Sessions.Clear;
using Laneforge.App.Sessions.Continue;
using Laneforge.App.Sessions.Get;
using Laneforge.App.Sessions.GetEvents;
using Laneforge.App.Sessions.Interrupt;
using Laneforge.App.Sessions.List;
using Laneforge.App.Sessions.MarkRead;
using Laneforge.App.Sessions.Send;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Sessions.Stop;
using Laneforge.App.Sessions.Unarchive;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Requests;
using Laneforge.Contracts.Sessions.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Sessions;

internal static class SessionEndpoints
{
    private const int DefaultEventLimit = 500;

    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Agents.Collection, static async (
                    [FromQuery] Guid? laneId,
                    [FromQuery] bool? includeArchived,
                    [FromQuery] string? after,
                    [FromQuery] int? take,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                await mediator.Send(new GetSessionsQuery(laneId, includeArchived ?? false, after, take ?? GetSessionsQuery.DefaultTake), cancellationToken))
            .WithName("GetSessions").WithTags("Sessions").Produces<GetSessionsResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapGet(AgentRoute.Typed(ApiRoutes.Agents.ById), static async ([FromRoute] Guid agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetSessionQuery(agentId), cancellationToken))
            .WithName("GetSession").WithTags("Sessions").Produces<AgentSessionContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Agents.Collection, static async ([FromBody] StartSessionRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var session = await mediator.Send(
                        new StartSessionCommand(
                            request.AgentId,
                            request.LaneId,
                            request.Prompt ?? string.Empty,
                            request.Mode,
                            request.AttachmentIds ?? [],
                            request.Model,
                            request.Effort,
                            request.Purpose),
                        cancellationToken);
                    return TypedResults.Created(ApiRoutes.Agents.ById.Replace("{agentId}", session.Id.ToString(), StringComparison.Ordinal), session);
                })
            .WithName("StartSession").WithTags("Sessions").Produces<AgentSessionContract>(StatusCodes.Status201Created)
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Messages), static async ([FromRoute] Guid agentId, [FromBody] SendAgentMessageRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new SendMessageCommand(agentId, request.Prompt ?? string.Empty, request.AttachmentIds ?? [], request.Purpose), cancellationToken))
            .WithName("SendMessage").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Continue), static async ([FromRoute] Guid agentId, [FromBody] ContinueAgentRequest? request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ContinueSessionCommand(agentId, request?.TerminalClosed ?? false), cancellationToken))
            .WithName("ContinueSession").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Interrupt), static async ([FromRoute] Guid agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new InterruptSessionCommand(agentId), cancellationToken))
            .WithName("InterruptSession").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Stop), static async ([FromRoute] Guid agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new StopSessionCommand(agentId), cancellationToken))
            .WithName("StopSession").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Clear), static async ([FromRoute] Guid agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ClearSessionCommand(agentId), cancellationToken))
            .WithName("ClearSession").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Mode), static async ([FromRoute] Guid agentId, [FromBody] ChangeAgentModeRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ChangeSessionModeCommand(agentId, request.Mode), cancellationToken))
            .WithName("ChangeSessionMode").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Model), static async ([FromRoute] Guid agentId, [FromBody] ChangeAgentModelRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ChangeSessionModelCommand(agentId, request.Model, request.Effort), cancellationToken))
            .WithName("ChangeSessionModel").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Archive), static async ([FromRoute] Guid agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ArchiveSessionCommand(agentId), cancellationToken))
            .WithName("ArchiveSession").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Unarchive), static async ([FromRoute] Guid agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new UnarchiveSessionCommand(agentId), cancellationToken))
            .WithName("UnarchiveSession").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(AgentRoute.Typed(ApiRoutes.Agents.Read), static async ([FromRoute] Guid agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new MarkSessionReadCommand(agentId), cancellationToken))
            .WithName("MarkSessionRead").WithTags("Sessions").Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(AgentRoute.Typed(ApiRoutes.Agents.Events), static async ([FromRoute] Guid agentId, [FromQuery] long? after, [FromQuery] long? before, [FromQuery] int? limit, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetSessionEventsQuery(agentId, after, before, limit ?? DefaultEventLimit), cancellationToken))
            .WithName("GetSessionEvents").WithTags("Sessions").Produces<IReadOnlyList<AgentEventContract>>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPendingInputEndpoints();
        app.MapSessionImportEndpoints();
        return app;
    }
}
