using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentFactory(params FakeAgent[] agents) : IAgentFactory
{
    public IReadOnlyList<IAgent> All { get; } = [.. agents];

    public IAgent Get(AgentId id) =>
        All.FirstOrDefault(agent => agent.Descriptor.Id == id) ?? throw new AgentNotFoundException(id);
}
