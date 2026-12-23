using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Events;

internal sealed record AppliedEffects(
    Guid SessionId,
    Guid RepositoryId,
    Guid LaneId,
    AgentId AgentId,
    bool TurnEnded,
    bool FileChanged,
    UsageLimitReading? UsageLimits,
    Guid? LaneDeletionId)
{
    public static AppliedEffects None(AgentSessionRecord session) =>
        new(session.Id, session.RepositoryId, session.LaneId, session.AgentId, false, false, null, session.LaneDeletionId);
}
