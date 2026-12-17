using Laneforge.Agents.Claude.Sessions;

namespace Laneforge.Agents.Claude.LiveSessions;

[SingletonService]
internal sealed class ClaudeLiveSessions(ClaudeAgentsProbe probe, ClaudeSessions sessions) : IAgentLiveSessions
{
    public async Task<bool> IsHeldAsync(string externalSessionId, AgentSettings settings, CancellationToken cancellationToken)
    {
        var running = await probe.ListAsync(settings, cancellationToken);
        for (var index = 0; index < running.Count; index++)
        {
            if (running[index].Matches(externalSessionId))
            {
                return true;
            }
        }

        return false;
    }

    public Task DeliverAsync(string externalSessionId, QueuedMessage message, AgentSettings settings, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Claude Code is an exclusive agent; queued messages are taken through its Stop and wait hooks.");

    public Task<IAgentSession> AttachAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        sessions.ResumeAsync(externalSessionId, options, cancellationToken);
}
