using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;

namespace Laneforge.App.Settings;

[SingletonService(typeof(IAgentSettingsProvider))]
internal sealed class AgentSettingsProvider(ISettings<AgentsSettings> settings) : IAgentSettingsProvider
{
    public AgentSettings For(AgentId agentId) => settings.Current.For(agentId);
}
