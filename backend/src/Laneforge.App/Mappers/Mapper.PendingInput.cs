using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.PendingInputs.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static PendingInputContract Map(PendingInputEntry entry) =>
        new(
            entry.Id,
            entry.SessionId,
            entry.LaneId,
            Map(entry.Request.Kind),
            entry.Source,
            PendingInputStatusContract.Open,
            Map(entry.Request.Action),
            PendingInputTitles.Of(entry.Request.Action, entry.Request.ToolName, entry.Request.Subject),
            entry.Request.Detail,
            entry.Request.Reason,
            entry.Request.WorkingDirectory,
            entry.Request.ToolName,
            entry.Request.ToolUseId,
            entry.Request.ToolInput,
            Map(entry.Request.Questions),
            entry.Request.CanAllowForSession,
            entry.Request.IsSubagent,
            entry.CreatedAt,
            null,
            null);

    public static PendingInputContract Map(ResolvedPendingInputRecord record) =>
        new(
            record.Id,
            record.SessionId,
            record.LaneId,
            record.Kind,
            record.Source,
            record.Status,
            record.Action,
            PendingInputTitles.Of(Map(record.Action), record.ToolName, record.Detail),
            record.Detail,
            record.Reason,
            record.WorkingDirectory,
            record.ToolName,
            null,
            null,
            [],
            false,
            record.IsSubagent,
            record.CreatedAt,
            record.ResolvedAt,
            record.Decision);
}
