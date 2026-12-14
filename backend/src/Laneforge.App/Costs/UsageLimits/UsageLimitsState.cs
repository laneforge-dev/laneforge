using System.Collections.Concurrent;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.App.Costs.UsageLimits;

[SingletonService]
internal sealed class UsageLimitsState
{
    private readonly ConcurrentDictionary<AgentId, UsageLimitReading> _latest = new();

    public void Offer(AgentId agentId, UsageLimitReading reading) => _latest[agentId] = reading;

    public UsageLimitReading? Find(AgentId agentId) => _latest.TryGetValue(agentId, out var reading) ? reading : null;
}
