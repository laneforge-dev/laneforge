using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Catalog;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.UsageLimits;

namespace Laneforge.Agents.Codex.Sessions;

[SingletonService]
internal sealed class CodexSessions(
    CodexConnector connector,
    CodexRateLimitFeed rateLimits,
    CodexModels models,
    IOptions<CodexOptions> options) : IAgentSessions
{
    public Task<IAgentSession> StartAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        OpenAsync(options, null, CodexOpenMode.New, CodexTransportPreference.DaemonOrStdio, cancellationToken);

    public Task<IAgentSession> ResumeAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        OpenAsync(options, externalSessionId, CodexOpenMode.Resume, CodexTransportPreference.DaemonOrStdio, cancellationToken);

    public Task<IAgentSession> ForkAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        OpenAsync(options, externalSessionId, CodexOpenMode.Fork, CodexTransportPreference.DaemonOrStdio, cancellationToken);

    public Task<IAgentSession> AttachAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        OpenAsync(options, externalSessionId, CodexOpenMode.Resume, CodexTransportPreference.DaemonOnly, cancellationToken);

    private async Task<IAgentSession> OpenAsync(
        AgentSessionOptions sessionOptions, string? thread, CodexOpenMode mode, CodexTransportPreference preference, CancellationToken cancellationToken)
    {
        var client = await connector.ConnectAsync(new CodexConnectRequest(sessionOptions.Settings, sessionOptions.WorkingDirectory, preference), cancellationToken);
        try
        {
            var state = new CodexSessionState(sessionOptions.WorkingDirectory)
            {
                SelectedModel = sessionOptions.Model,
                SelectedEffort = sessionOptions.Effort,
                ModelOverridden = sessionOptions.Model is { Length: > 0 } || sessionOptions.Effort is { Length: > 0 }
            };
            using var started = mode switch
            {
                CodexOpenMode.Resume => await ResumeOrForkAsync(client, thread!, sessionOptions, cancellationToken),
                CodexOpenMode.Fork => await client.RequestAsync(
                    CodexMethods.ThreadFork, CodexMessages.ThreadFork(thread!, sessionOptions), CodexJsonContext.Default.ThreadParams, cancellationToken),
                _ => await client.RequestAsync(
                    CodexMethods.ThreadStart, CodexMessages.ThreadStart(sessionOptions), CodexJsonContext.Default.ThreadParams, cancellationToken)
            };
            var result = started.Read(CodexJsonContext.Default.ThreadStartResult);
            state.ThreadId = result?.Thread?.Id is { Length: > 0 } threadId
                ? threadId
                : throw new AgentStartFailedException(CodexAgent.Id, "Codex did not return a thread id.", new AgentFailure(AgentFailureReason.UnknownAnswer));
            state.Model = result.Model;
            if (state.ModelOverridden)
            {
                await models.EnsureLoadedAsync(sessionOptions.Settings, cancellationToken);
            }

            return new CodexSession(client, state, rateLimits, options.Value, current => models.ForTurn(sessionOptions.Settings, current.SelectedModel, current.SelectedEffort, current.ModelOverridden));
        }
        catch (Exception exception) when (exception is CodexRpcException or IOException)
        {
            await client.DisposeAsync();
            throw new AgentStartFailedException(CodexAgent.Id, $"Codex app-server did not start: {exception.Message}", AgentFailure.From(exception), exception);
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    private static async Task<CodexResponse> ResumeOrForkAsync(
        CodexAppServerClient client, string thread, AgentSessionOptions options, CancellationToken cancellationToken)
    {
        try
        {
            return await client.RequestAsync(
                CodexMethods.ThreadResume, CodexMessages.ThreadResume(thread, options), CodexJsonContext.Default.ThreadParams, cancellationToken);
        }
        catch (CodexRpcException exception) when (exception.IsActiveWriter)
        {
            return await client.RequestAsync(
                CodexMethods.ThreadFork, CodexMessages.ThreadFork(thread, options), CodexJsonContext.Default.ThreadParams, cancellationToken);
        }
    }
}
