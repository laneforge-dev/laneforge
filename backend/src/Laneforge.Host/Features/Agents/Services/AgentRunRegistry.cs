using System.Collections.Concurrent;
using Laneforge.Host.Features.Agents.Models;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class AgentRunRegistry
{
    public ConcurrentDictionary<Guid, LiveAgentRun> Runs { get; } = new();

    public bool IsLive(Guid sessionId) => Runs.ContainsKey(sessionId);
}
