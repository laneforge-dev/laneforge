using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Live;
using Laneforge.App.Live.CancelQueuedMessage;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Contracts.Live.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Server.Errors;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Live;

internal static class LiveEndpoints
{
    public static IEndpointRouteBuilder MapLiveEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.Hooks.ByAgent, HandleHookAsync)
            .WithName("HandleHook")
            .WithTags("Live")
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .Produces(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesStandardErrors(StatusCodes.Status404NotFound)
            .RequireClient(ClientKind.Cli);
        app.MapPost(ApiRoutes.Live.LauncherByAgent, ReportLauncherAsync)
            .WithName("ReportLauncher")
            .WithTags("Live")
            .Produces<LauncherDecision>()
            .ProducesStandardErrors()
            .RequireClient(ClientKind.Cli);
        app.MapDelete(ApiRoutes.Agents.QueuedMessage, CancelQueuedMessageAsync)
            .WithName("CancelQueuedMessage")
            .WithTags("Live")
            .Produces<AgentSessionContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound)
            .RequireClient(ClientKind.Ui);
        return app;
    }

    private static async Task HandleHookAsync(
        [FromRoute] string agentId,
        [FromRoute] string hookKind,
        HttpContext context,
        [FromServices] ILiveApp live,
        [FromServices] IBufferPool pool,
        [FromServices] ProblemResponses problems,
        CancellationToken cancellationToken)
    {
        if (!AgentHookKindText.TryParse(hookKind, out var kind))
        {
            await problems.WriteAsync(context, StatusCodes.Status404NotFound, "Hook not supported", $"Hook kind '{hookKind}' is unknown.", AgentsErrorCodes.HookUnsupported, new ErrorValues { { "hook", hookKind } });
            return;
        }

        using var body = await RequestBodies.ReadAsync(context.Request.BodyReader, pool, cancellationToken);
        var reply = await live.HookAsync(new AgentId(agentId), kind, body.Written, cancellationToken);
        using var replyBody = reply.Body;
        switch (reply.Status)
        {
            case HookReplyStatus.Answered when replyBody is { Length: > 0 }:
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "application/json";
                await context.Response.BodyWriter.WriteAsync(replyBody.Written, cancellationToken);
                break;
            case HookReplyStatus.Retry:
                context.Response.StatusCode = StatusCodes.Status202Accepted;
                break;
            default:
                context.Response.StatusCode = StatusCodes.Status204NoContent;
                break;
        }
    }

    private static async Task<LauncherDecision> ReportLauncherAsync(
        [FromRoute] string agentId,
        [FromBody] LauncherReport report,
        [FromServices] ILiveApp live,
        CancellationToken cancellationToken) =>
        LauncherMapping.ToContract(await live.ReportLauncherAsync(LauncherMapping.ToAgent(agentId, report), cancellationToken));

    private static async Task<AgentSessionContract> CancelQueuedMessageAsync(
        [FromRoute] Guid agentId,
        [FromRoute] Guid messageId,
        [FromServices] IMediator mediator,
        CancellationToken cancellationToken) =>
        await mediator.Send(new CancelQueuedMessageCommand(agentId, messageId), cancellationToken);
}
