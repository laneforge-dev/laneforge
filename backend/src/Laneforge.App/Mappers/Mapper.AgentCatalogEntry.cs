using Laneforge.Agents.Models.Identity;
using Laneforge.App.AgentCatalog;
using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentCatalogEntryContract Map(AgentDescriptor agent, AgentCondition condition) =>
        new(
            agent.Id.Value,
            agent.DisplayName,
            Map(agent.LiveMode),
            agent.CanForkActiveSession,
            agent.HasUsageLimits,
            Map(condition.Readiness),
            Map(condition.Hooks));
}
