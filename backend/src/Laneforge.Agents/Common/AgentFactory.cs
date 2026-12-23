using System.Collections.Frozen;

namespace Laneforge.Agents.Common;

[SingletonService(typeof(IAgentFactory))]
internal sealed class AgentFactory : IAgentFactory
{
    private readonly FrozenDictionary<AgentId, IAgent> _byId;

    public AgentFactory(IEnumerable<IAgent> agents)
    {
        var all = new List<IAgent>();
        var byId = new Dictionary<AgentId, IAgent>();
        foreach (var agent in agents)
        {
            if (!byId.TryAdd(agent.Descriptor.Id, agent))
            {
                throw new InvalidOperationException($"Agent '{agent.Descriptor.Id.Value}' is registered twice.");
            }

            all.Add(agent);
        }

        All = all;
        _byId = byId.ToFrozenDictionary();
    }

    public IReadOnlyList<IAgent> All { get; }

    public IAgent Get(AgentId id) => _byId.TryGetValue(id, out var agent) ? agent : throw new AgentNotFoundException(id);
}
