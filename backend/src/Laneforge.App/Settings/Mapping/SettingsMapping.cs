using Laneforge.Agents.Abstraction;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;

namespace Laneforge.App.Settings.Mapping;

[SingletonService]
internal sealed class SettingsMapping(ISettings<AgentsSettings> agentsSettings, IAgentFactory agents, PreferredAgentResolver preferred)
{
    public async Task<SettingsContract> ToContractAsync(GeneralSettings general, CancellationToken cancellationToken)
    {
        var choice = await preferred.ResolveAsync(general, cancellationToken);
        return new SettingsContract(
            general.DefaultMode,
            choice.Agent.Value,
            choice.MissingAgentId,
            general.ConciseResponses,
            general.CompactCommandOutput,
            general.Editor,
            general.DiscoverSessions,
            AgentPaths(agentsSettings.Current));
    }

    private AgentPathContract[] AgentPaths(AgentsSettings settings)
    {
        var all = agents.All;
        var paths = new AgentPathContract[all.Count];
        for (var index = 0; index < all.Count; index++)
        {
            var id = all[index].Descriptor.Id.Value;
            paths[index] = new AgentPathContract(id, settings.Agents.GetValueOrDefault(id)?.ExecutablePath);
        }

        return paths;
    }
}
