using Laneforge.Agents.Models.Identity;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Start;

internal static class AgentSessionFactory
{
    public static AgentSessionRecord NewManaged(AgentId agentId, LaneRecord lane, string cwd, string mode, bool conciseResponses, bool compactCommandOutput, string title, DateTimeOffset now) =>
        new()
        {
            Id = Guid.NewGuid(),
            Kind = AgentSessionKindContract.Managed,
            AgentId = agentId,
            RepositoryId = lane.RepositoryId,
            LaneId = lane.Id,
            Cwd = cwd,
            Mode = mode,
            Status = AgentSessionStatusContract.Starting,
            Title = title,
            ConciseResponses = conciseResponses,
            CompactCommandOutput = compactCommandOutput,
            CreatedAt = now,
            UpdatedAt = now
        };
}
