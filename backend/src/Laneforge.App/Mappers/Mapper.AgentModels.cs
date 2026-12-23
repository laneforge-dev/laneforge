using Laneforge.Agents.Models.Catalog;
using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentModelsContract Map(string agentId, AgentModelCatalog catalog)
    {
        var models = new AgentModelContract[catalog.Models.Count];
        for (var index = 0; index < models.Length; index++)
        {
            models[index] = Map(catalog.Models[index]);
        }

        return new AgentModelsContract(agentId, catalog.DefaultEffortLevels, models);
    }
}
