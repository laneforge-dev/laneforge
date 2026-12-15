using Laneforge.Agents.Abstraction;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;

namespace Laneforge.App.Settings;

[SingletonService]
internal sealed class PreferredAgentResolver(IAgentFactory agents, ISettings<AgentsSettings> agentsSettings)
{
    public async Task<PreferredAgentChoice> ResolveAsync(GeneralSettings settings, CancellationToken cancellationToken)
    {
        var all = agents.All;
        if (settings.PreferredAgent is { } stored)
        {
            for (var index = 0; index < all.Count; index++)
            {
                if (all[index].Descriptor.Id.Value == stored)
                {
                    return new PreferredAgentChoice(all[index].Descriptor.Id, null);
                }
            }
        }

        for (var index = 0; index < all.Count; index++)
        {
            var agent = all[index];
            var readiness = await agent.Installation.InspectAsync(agentsSettings.Current.For(agent.Descriptor.Id), cancellationToken);
            if (readiness.IsUsable)
            {
                return new PreferredAgentChoice(agent.Descriptor.Id, settings.PreferredAgent);
            }
        }

        return new PreferredAgentChoice(all[0].Descriptor.Id, settings.PreferredAgent);
    }
}
