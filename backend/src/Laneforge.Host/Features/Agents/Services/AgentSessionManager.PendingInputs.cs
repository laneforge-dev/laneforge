using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.PendingInputs;
using Laneforge.Host.Features.Agents.Models;

namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    private const string IdleTitle = "Waiting for your next message";
    private const int IdleDetailLength = 600;

    private static bool IsBlocking(PendingInputKind kind) => kind != PendingInputKind.Idle;

    private bool HandleInputEvent(Guid sessionId, LiveAgentRun live, AgentEvent agentEvent)
    {
        switch (agentEvent)
        {
            case { Kind: AgentEventKind.InputRequested, InputRequest: { } request }:
                var pending = pendingInputs.Register(sessionId, PendingInputSource.Managed, request);
                live.PendingInputs[request.RequestId] = pending.Id;
                _ = DeliverAnswerAsync(sessionId, live, pending.Id, request);
                return true;
            case { Kind: AgentEventKind.InputCancelled, RequestId: { } requestId }:
                if (live.PendingInputs.TryRemove(requestId, out var pendingId))
                {
                    pendingInputs.Resolve(pendingId, PendingInputStatus.Cancelled);
                }

                return true;
            case { Kind: AgentEventKind.InputRequested or AgentEventKind.InputCancelled }:
                return true;
            case { Kind: AgentEventKind.Text, Text: { Length: > 0 } text }:
                live.LastText = text;
                return false;
            default:
                return false;
        }
    }

    private void OnTurnEnded(Guid sessionId, LiveAgentRun live)
    {
        pendingInputs.ResolveAll(sessionId, PendingInputStatus.Cancelled, IsBlocking);
        live.PendingInputs.Clear();

        if (pendingInputs.OpenFor(sessionId).Any(entry => entry.Request.Kind == PendingInputKind.Idle))
        {
            return;
        }

        pendingInputs.Register(
            sessionId,
            PendingInputSource.Managed,
            new PendingInputRequest($"idle-{Guid.NewGuid():N}", PendingInputKind.Idle, IdleTitle, Excerpt(live.LastText)));
    }

    private bool DenyOpenRequests(Guid sessionId, string prompt)
    {
        var denied = false;
        foreach (var entry in pendingInputs.OpenFor(sessionId)
                     .Where(entry => entry.Source == PendingInputSource.Managed && IsBlocking(entry.Request.Kind)))
        {
            denied |= pendingInputs.TryAnswer(entry.Id, new PendingInputAnswer(PendingInputDecision.Deny, prompt));
        }

        return denied;
    }

    private async Task DeliverAnswerAsync(Guid sessionId, LiveAgentRun live, Guid pendingId, PendingInputRequest request)
    {
        var answer = await pendingInputs.WaitForAnswerAsync(pendingId, null, CancellationToken.None);
        live.PendingInputs.TryRemove(request.RequestId, out _);
        if (answer is null)
        {
            return;
        }

        try
        {
            await live.Run.RespondAsync(request.RequestId, answer, CancellationToken.None);
            await ApplyEventAsync(
                sessionId,
                new AgentEvent(
                    AgentEventKind.InputResolved,
                    Text: PendingInputSummary.Describe(request, answer),
                    ToolName: request.ToolName,
                    ToolUseId: request.ToolUseId,
                    IsError: answer.Decision == PendingInputDecision.Deny));

            if (request.Kind == PendingInputKind.Plan && answer.Decision != PendingInputDecision.Deny)
            {
                var mode = answer.PlanMode ?? AgentModes.AcceptEdits;
                live.Mode = mode;
                await ApplyEventAsync(sessionId, new AgentEvent(AgentEventKind.ModeChanged, Text: mode));
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or StoreException)
        {
            LogAnswerFailed(sessionId, exception);
        }
    }

    private static string? Excerpt(string? text) =>
        text is { Length: > IdleDetailLength } ? $"{text[..IdleDetailLength].TrimEnd()}…" : text;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sending an answer to agent session {SessionId} failed")]
    private partial void LogAnswerFailed(Guid sessionId, Exception exception);
}
