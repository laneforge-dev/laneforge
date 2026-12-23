using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Sessions.Runtime;

internal readonly record struct LiveSessionStart(Guid SessionId, Guid RepositoryId, Guid LaneId, AgentId AgentId, IAgentSession Session, string Mode, KeyedLockLease LaneLease)
{
    public string? Model { get; init; }

    public string? Effort { get; init; }
}
