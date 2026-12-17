using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Abstraction.Settings;

public interface IAgentSettingsProvider
{
    AgentSettings For(AgentId agentId);
}
