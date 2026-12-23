using Laneforge.Agents.Abstraction;
using Laneforge.App.Settings.Models;
using Laneforge.Contracts.Settings.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentModelDefaultContract[] MapModelDefaults(AgentsSettings settings, IReadOnlyList<IAgent> agents)
    {
        var defaults = new AgentModelDefaultContract[agents.Count];
        for (var index = 0; index < agents.Count; index++)
        {
            var id = agents[index].Descriptor.Id.Value;
            var entry = settings.Agents.GetValueOrDefault(id);
            defaults[index] = new AgentModelDefaultContract(id, entry?.DefaultModel, entry?.DefaultEffort);
        }

        return defaults;
    }
}
