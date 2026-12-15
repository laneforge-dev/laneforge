using Laneforge.Agents.Models.Events;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentSessionStatusContract Map(AgentStatus status) => status switch
    {
        AgentStatus.Starting => AgentSessionStatusContract.Starting,
        AgentStatus.Running => AgentSessionStatusContract.Running,
        AgentStatus.Idle => AgentSessionStatusContract.Idle,
        AgentStatus.Stopped => AgentSessionStatusContract.Stopped,
        _ => AgentSessionStatusContract.Failed
    };
}
