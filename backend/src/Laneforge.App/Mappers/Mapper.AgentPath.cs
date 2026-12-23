using Laneforge.Agents.Abstraction;
using Laneforge.App.Settings.Models;
using Laneforge.Contracts.Settings.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentPathContract[] Map(AgentsSettings settings, IReadOnlyList<IAgent> agents)
    {
        var paths = new AgentPathContract[agents.Count];
        for (var index = 0; index < agents.Count; index++)
        {
            var id = agents[index].Descriptor.Id.Value;
            paths[index] = new AgentPathContract(id, settings.Agents.GetValueOrDefault(id)?.ExecutablePath);
        }

        return paths;
    }
}
