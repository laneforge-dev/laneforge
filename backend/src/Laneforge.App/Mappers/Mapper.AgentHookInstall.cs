using Laneforge.Agents.Models.Hooks;
using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentHookInstallContract Map(AgentHookInstallState hooks) => new(Map(hooks.Status), Map(hooks.Message));
}
