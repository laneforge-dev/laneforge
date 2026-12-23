using Laneforge.Agents.Models.Catalog;
using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentModelContract Map(AgentModel model) =>
        new(model.Id, model.DisplayName, model.EffortLevels.Count > 0, model.EffortLevels);
}
