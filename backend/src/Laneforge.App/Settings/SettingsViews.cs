using Laneforge.Agents.Abstraction;
using Laneforge.App.Mappers;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;

namespace Laneforge.App.Settings;

[SingletonService]
internal sealed class SettingsViews(ISettings<AgentsSettings> agentsSettings, IAgentFactory agents, PreferredAgentResolver preferred)
{
    public async Task<SettingsContract> ToContractAsync(GeneralSettings general, CancellationToken cancellationToken)
    {
        var choice = await preferred.ResolveAsync(general, cancellationToken);
        return Mapper.Map(general, choice, Mapper.Map(agentsSettings.Current, agents.All));
    }
}
