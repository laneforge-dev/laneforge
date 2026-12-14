using System.Runtime.CompilerServices;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Requests;

namespace Laneforge.Agents.Codex.UsageLimits;

[SingletonService]
internal sealed class CodexUsageLimits(CodexConnector connector, CodexRateLimitFeed feed) : IAgentUsageLimits
{
    public async Task<UsageLimitReading> ReadAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            await using var client = await connector.ConnectAsync(new CodexConnectRequest(settings, null, CodexTransportPreference.DaemonOrStdio), cancellationToken);
            UsageLimitReading reading;
            using (var response = await client.RequestAsync(CodexMethods.RateLimitsRead, new RateLimitsReadParams(true), CodexJsonContext.Default.RateLimitsReadParams, cancellationToken))
            {
                reading = CodexRateLimitsMapper.FromResult(response.Read(CodexJsonContext.Default.RateLimitsReadResult));
            }

            await client.CloseAsync(cancellationToken);
            return reading;
        }
        catch (CodexRpcException exception) when (exception.Code is not null)
        {
            return CodexRateLimitsMapper.FromError(exception.Message);
        }
        catch (Exception exception) when (exception is CodexRpcException or AgentStartFailedException or AgentUnavailableException or IOException)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Codex did not answer the usage request.");
        }
    }

    public async IAsyncEnumerable<UsageLimitReading> Updates(AgentSettings settings, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var reading in feed.ReadAllAsync(cancellationToken))
        {
            yield return reading;
        }
    }
}
