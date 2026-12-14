using Laneforge.Agents.Models.Events;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Mapping;

internal static class SessionStatusMapping
{
    public static AgentSessionStatusContract From(AgentStatus status) => status switch
    {
        AgentStatus.Starting => AgentSessionStatusContract.Starting,
        AgentStatus.Running => AgentSessionStatusContract.Running,
        AgentStatus.Idle => AgentSessionStatusContract.Idle,
        AgentStatus.Stopped => AgentSessionStatusContract.Stopped,
        _ => AgentSessionStatusContract.Failed
    };

    public static bool IsActive(AgentSessionStatusContract status) =>
        status is AgentSessionStatusContract.Starting or AgentSessionStatusContract.Running;
}
