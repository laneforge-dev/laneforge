using Laneforge.Agents.Abstraction;
using Laneforge.App.Mappers;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;

namespace Laneforge.App.Settings;

[SingletonService]
internal sealed class SettingsViews(ISettings<AgentsSettings> agentsSettings, ISettings<LastUsedAgentSettings> lastUsed, IAgentFactory agents)
{
    public SettingsContract ToContract(GeneralSettings general)
    {
        var current = agentsSettings.Current;
        return Mapper.Map(general, Mapper.Map(current, agents.All), Mapper.MapModelDefaults(current, agents.All), Mapper.Map(lastUsed.Current));
    }
}
