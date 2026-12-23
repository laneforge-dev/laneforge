using Laneforge.App.Settings.Models;
using Laneforge.Contracts.Settings.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentModelChoiceContract? Map(LastUsedAgentSettings settings) =>
        settings.AgentId is { Length: > 0 } agentId ? new AgentModelChoiceContract(agentId, settings.Model, settings.Effort) : null;
}
