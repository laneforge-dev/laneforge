namespace Laneforge.Agents.Abstraction;

public interface IAgentFactory
{
    IReadOnlyList<IAgent> All { get; }
    IAgent Get(AgentId id);
}
