using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Live;

namespace Laneforge.Server.Endpoints.Live;

internal sealed class HookResult(ILiveApp live, AgentId agentId, AgentHookKind kind, ReadOnlyMemory<byte> payload) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var response = httpContext.Response;
        var stopping = httpContext.RequestServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        var reply = await AskAsync(httpContext.RequestAborted, stopping);
        using var body = reply?.Body;
        switch (reply?.Status)
        {
            case HookReplyStatus.Answered when body is { Length: > 0 }:
                response.StatusCode = StatusCodes.Status200OK;
                response.ContentType = "application/json";
                await response.BodyWriter.WriteAsync(body.Written, httpContext.RequestAborted);
                break;
            case not HookReplyStatus.Answered when stopping.IsCancellationRequested:
                response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                break;
            case HookReplyStatus.Retry:
                response.StatusCode = StatusCodes.Status202Accepted;
                break;
            default:
                response.StatusCode = StatusCodes.Status204NoContent;
                break;
        }
    }

    private async Task<HookReply?> AskAsync(CancellationToken aborted, CancellationToken stopping)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(aborted, stopping);
        try
        {
            return await live.HookAsync(agentId, kind, payload, linked.Token);
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            return null;
        }
    }
}
