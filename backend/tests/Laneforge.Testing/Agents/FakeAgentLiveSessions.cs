using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentLiveSessions(AgentLiveMode liveMode, FakeAgentSessions sessions) : IAgentLiveSessions
{
    private readonly HashSet<string> _held = new(StringComparer.Ordinal);
    private readonly List<QueuedMessage> _delivered = [];

    public IReadOnlyList<QueuedMessage> Delivered => _delivered;

    public FakeAgentLiveSessions Held(string externalSessionId)
    {
        lock (_held)
        {
            _held.Add(externalSessionId);
        }

        return this;
    }

    public FakeAgentLiveSessions Released(string externalSessionId)
    {
        lock (_held)
        {
            _held.Remove(externalSessionId);
        }

        return this;
    }

    public Task<bool> IsHeldAsync(string externalSessionId, AgentSettings settings, CancellationToken cancellationToken)
    {
        lock (_held)
        {
            return Task.FromResult(liveMode == AgentLiveMode.Exclusive && _held.Contains(externalSessionId));
        }
    }

    public Task DeliverAsync(string externalSessionId, QueuedMessage message, AgentSettings settings, CancellationToken cancellationToken)
    {
        if (liveMode == AgentLiveMode.Exclusive)
        {
            throw new NotSupportedException("Exclusive agents take queued messages through hooks.");
        }

        lock (_held)
        {
            _delivered.Add(message);
        }

        return Task.CompletedTask;
    }

    public Task<IAgentSession> AttachAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        sessions.Create(externalSessionId, options);
}
