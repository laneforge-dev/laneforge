using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Attachments;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Daemon;
using Laneforge.Agents.Codex.Sessions;

namespace Laneforge.Agents.Codex.LiveSessions;

[SingletonService]
internal sealed class CodexLiveSessions(CodexConnector connector, CodexSessions sessions, CodexQueueCommand queueCommand) : IAgentLiveSessions
{
    public Task<bool> IsHeldAsync(string externalSessionId, AgentSettings settings, CancellationToken cancellationToken) => Task.FromResult(false);

    public async Task DeliverAsync(string externalSessionId, QueuedMessage message, AgentSettings settings, CancellationToken cancellationToken)
    {
        var plan = CodexAttachmentPlanner.Plan(message.Attachments);
        await using var client = await connector.ConnectAsync(new CodexConnectRequest(settings, null, CodexTransportPreference.DaemonOnly), cancellationToken);
        try
        {
            using (await client.RequestAsync(
                       CodexMethods.ThreadResume, new ThreadResumeLiveParams(externalSessionId), CodexJsonContext.Default.ThreadResumeLiveParams, cancellationToken))
            {
            }

            try
            {
                using var started = await client.RequestAsync(
                    CodexMethods.TurnStart, CodexMessages.TurnStart(externalSessionId, message.Text, plan), CodexJsonContext.Default.TurnStartParams, cancellationToken);
            }
            catch (CodexRpcException exception) when (CodexRpcErrors.IsTurnActive(exception) || CodexRpcErrors.IsNoRolloutFound(exception))
            {
                await queueCommand.RunAsync(externalSessionId, message, settings, cancellationToken);
            }
        }
        catch (CodexRpcException exception)
        {
            throw new AgentSendFailedException(CodexAgent.Id, $"Codex did not take the message: {exception.Message}", exception);
        }
        finally
        {
            await UnsubscribeAsync(client, externalSessionId);
        }
    }

    public Task<IAgentSession> AttachAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        sessions.AttachAsync(externalSessionId, options, cancellationToken);

    private static async Task UnsubscribeAsync(CodexAppServerClient client, string thread)
    {
        try
        {
            using var unsubscribed = await client.RequestAsync(
                CodexMethods.ThreadUnsubscribe, new ThreadUnsubscribeParams(thread), CodexJsonContext.Default.ThreadUnsubscribeParams, CancellationToken.None);
        }
        catch (CodexRpcException)
        {
        }

        await client.CloseAsync(CancellationToken.None);
    }
}
