using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentSessionContract Map(AgentSessionRecord session, SessionRuntimeView runtime) =>
        new(
            session.Id,
            session.Kind,
            session.AgentId.Value,
            session.RepositoryId,
            session.LaneId,
            session.ExternalSessionId,
            session.Cwd,
            session.Mode,
            session.Status,
            session.Title,
            session.TotalCostUsd,
            session.CostEstimated,
            runtime.IsLive,
            session.CreatedAt,
            session.UpdatedAt,
            runtime.IsConnected,
            runtime.QueuedMessages,
            session.ArchivedAt,
            session is { LastVerificationCommand: { } command, LastVerificationPassed: { } passed, LastVerificationAt: { } finishedAt }
                ? new AgentVerificationContract(command, passed, finishedAt)
                : null,
            session.Revision,
            session.LastResponseSequence,
            session.ReviewedSequence,
            session.LaneDeletionId is not null,
            session.Model,
            session.Effort,
            session.RunPurpose);
}
