using System.Runtime.CompilerServices;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Attachments;
using Laneforge.Agents.Codex.Catalog;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Daemon;
using Laneforge.Agents.Codex.Protocol.Requests;
using Laneforge.Agents.Codex.UsageLimits;
using Laneforge.Agents.Common.Attachments;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.Codex.Sessions;

internal sealed class CodexSession(
    CodexAppServerClient client,
    CodexSessionState state,
    CodexRateLimitFeed rateLimits,
    CodexOptions options,
    Func<CodexSessionState, CodexTurnModel> turnModel) : IAgentSession
{
    public string? ExternalSessionId => state.ThreadId;

    public async IAsyncEnumerable<AgentEvent> Events([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var batch = new List<AgentEvent>(8);
        await foreach (var incoming in client.ReadAsync(cancellationToken))
        {
            using (incoming)
            {
                if (incoming.Envelope.Kind == CodexEnvelopeKind.ServerRequest)
                {
                    await HandleServerRequestAsync(incoming, batch, cancellationToken);
                }
                else
                {
                    CodexEventParser.Parse(incoming.Envelope.Method, incoming.Body, state, batch);
                    if (incoming.Envelope.Method == CodexMethod.TurnCompleted && state.DenialFollowUp is { } followUp)
                    {
                        state.DenialFollowUp = null;
                        _ = SendDenialFollowUpAsync(followUp);
                    }
                }
            }

            for (var index = 0; index < batch.Count; index++)
            {
                if (batch[index] is UsageLimitsReported reported)
                {
                    rateLimits.Publish(reported.Reading);
                }

                yield return batch[index];
            }

            batch.Clear();
        }

        var exit = await client.WaitForExitAsync(cancellationToken);
        state.Approvals.Clear(batch, PendingInputStatus.SessionEnded);
        SessionEnd.From(exit, state.StopRequested, state.ThreadId, CodexAgent.Definition, resumeFailed: false, batch);
        for (var index = 0; index < batch.Count; index++)
        {
            yield return batch[index];
        }
    }

    public async Task<SentPrompt> SendAsync(AgentPrompt prompt, CancellationToken cancellationToken)
    {
        var thread = state.ThreadId ?? throw new AgentSendFailedException(CodexAgent.Id, "The Codex thread is not started.", new AgentFailure(AgentFailureReason.SessionMissing));
        var plan = CodexAttachmentPlanner.Plan(prompt.Attachments);
        var current = turnModel(state);
        try
        {
            using var response = await client.RequestAsync(
                CodexMethods.TurnStart, CodexMessages.TurnStart(thread, prompt.Text, plan, current.Model, current.Effort), CodexJsonContext.Default.TurnStartParams, cancellationToken);
        }
        catch (CodexRpcException exception)
        {
            throw new AgentSendFailedException(CodexAgent.Id, $"Codex did not start the turn: {exception.Message}", exception.Failure, exception);
        }

        return SentPrompts.From(plan);
    }

    public async Task RespondAsync(string requestId, PendingInputAnswer answer, CancellationToken cancellationToken)
    {
        var pending = state.Approvals.Take(requestId);
        await client.RespondAsync(pending.RpcId, CodexApprovals.Decision(pending, answer), cancellationToken);
        if (UserDenial.Reason(answer) is { } reason)
        {
            state.DenialFollowUp = UserDenial.Frame(PendingInputKind.Approval, reason);
        }
    }

    private async Task SendDenialFollowUpAsync(string text)
    {
        try
        {
            await SendAsync(new AgentPrompt(text, []), CancellationToken.None);
        }
        catch (Exception exception) when (exception is AgentSendFailedException or CodexRpcException or IOException or ObjectDisposedException)
        {
        }
    }

    public Task ChangeModelAsync(string? model, string? effort, CancellationToken cancellationToken)
    {
        state.ModelOverridden |= model is { Length: > 0 } || effort is { Length: > 0 } || state.SelectedModel is not null || state.SelectedEffort is not null;
        state.SelectedModel = model;
        state.SelectedEffort = effort;
        return Task.CompletedTask;
    }

    public async Task InterruptAsync(CancellationToken cancellationToken)
    {
        if (state is not { ThreadId: { } thread, ActiveTurnId: { } turn })
        {
            return;
        }

        try
        {
            using var response = await client.RequestAsync(
                CodexMethods.TurnInterrupt, new TurnInterruptParams(thread, turn), CodexJsonContext.Default.TurnInterruptParams, cancellationToken);
        }
        catch (CodexRpcException exception) when (exception.IsNoActiveTurn)
        {
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        state.StopRequested = true;
        try
        {
            await InterruptAsync(cancellationToken);
            if (client.Transport == CodexTransportKind.Daemon && state.ThreadId is { } thread)
            {
                using var response = await client.RequestAsync(
                    CodexMethods.ThreadUnsubscribe, new ThreadUnsubscribeParams(thread), CodexJsonContext.Default.ThreadUnsubscribeParams, cancellationToken);
            }
        }
        catch (CodexRpcException)
        {
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.StopTimeout);
        await client.CloseAsync(timeout.Token);
    }

    public ValueTask DisposeAsync() => client.DisposeAsync();

    private async ValueTask HandleServerRequestAsync(CodexIncoming incoming, List<AgentEvent> batch, CancellationToken cancellationToken)
    {
        var id = incoming.Envelope.RequestId!.Value;
        if (CodexApprovals.TryOpen(id, incoming.Envelope.Method, incoming.Body, state) is { } request)
        {
            batch.Add(new InputRequested(request));
            return;
        }

        if (CodexApprovals.IsUnsupported(incoming.Envelope.Method))
        {
            await client.RespondAsync(id, CodexApprovals.UnsupportedDecision(incoming.Envelope.Method), cancellationToken);
            batch.Add(new ErrorRaised(AgentsErrorCodes.ApprovalUnsupported, Values: new ErrorValues { { "agentId", CodexAgent.Id.Value }, { "method", incoming.MethodName() } }));
            return;
        }

        await client.RespondAsync(id, new CodexReplyError(CodexRpcErrors.MethodNotFound, $"Laneforge does not handle '{incoming.MethodName()}'."), cancellationToken);
    }
}
