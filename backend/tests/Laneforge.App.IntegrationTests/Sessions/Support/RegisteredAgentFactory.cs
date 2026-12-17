using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.IntegrationTests.Sessions.Support;

internal sealed class RegisteredAgentFactory(IEnumerable<IAgent> agents) : IAgentFactory
{
    public IReadOnlyList<IAgent> All { get; } = [.. agents];

    public IAgent Get(AgentId id) => All.Single(agent => agent.Descriptor.Id == id);
}
