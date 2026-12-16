using Laneforge.Agents.Abstraction;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Settings.Models;

namespace Laneforge.App.Settings;

[SingletonService]
internal sealed class PreferredAgentResolver(IAgentFactory agents, IAgentAvailability availability)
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
            var readiness = (await availability.GetAsync(all[index].Descriptor.Id, cancellationToken)).Readiness;
            if (readiness.IsUsable)
            {
                return new PreferredAgentChoice(all[index].Descriptor.Id, settings.PreferredAgent);
            }
        }

        return new PreferredAgentChoice(all[0].Descriptor.Id, settings.PreferredAgent);
    }
}
