using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.PendingInputs.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static ResolvedPendingInputRecord MapResolved(PendingInputEntry entry, PendingInputStatusContract status, PendingInputAnswer? answer, DateTimeOffset resolvedAt) =>
        new()
        {
            Id = entry.Id,
            SessionId = entry.SessionId,
            LaneId = entry.LaneId,
            Kind = Map(entry.Request.Kind),
            Source = entry.Source,
            Status = status,
            Decision = answer is null ? null : Map(answer.Decision),
            Title = entry.Request.Title,
            Detail = entry.Request.Detail,
            Reason = entry.Request.Reason,
            ToolName = entry.Request.ToolName,
            IsSubagent = entry.Request.IsSubagent,
            CreatedAt = entry.CreatedAt,
            ResolvedAt = resolvedAt
        };
}
