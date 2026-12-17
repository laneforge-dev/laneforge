using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Costs.Insights;

[ScopedService]
internal sealed class CostActivityReader(IStoreSqlReader sql, IRuntimeCaches caches)
{
    public ValueTask<SessionCostActivity> ReadAsync(SessionActivityKey key, CancellationToken cancellationToken) =>
        caches.GetOrCreateAsync(key, sql, LoadAsync, cancellationToken);

    private static async Task<SessionCostActivity> LoadAsync(SessionActivityKey key, IStoreSqlReader sql, CancellationToken cancellationToken)
    {
        StoreParameter[] parameters = [new("@session_id", key.SessionId)];
        var rows = await sql.QueryAsync(CostReportSql.Activity, parameters, CostActivityRow.Read, cancellationToken);
        var activity = new List<CostActivity>(rows.Count);
        for (var index = 0; index < rows.Count; index++)
        {
            if (ToActivity(rows[index]) is { } item)
            {
                activity.Add(item);
            }
        }

        return new SessionCostActivity(activity);
    }

    private static CostActivity? ToActivity(CostActivityRow row)
    {
        CostActivityKind? kind = row.Kind switch
        {
            "prompt" => CostActivityKind.Prompt,
            "toolUse" => CostActivityKind.ToolStarted,
            "toolResult" => CostActivityKind.ToolFinished,
            "fileChange" => CostActivityKind.FileChanged,
            "retry" => CostActivityKind.Retry,
            _ => null
        };
        if (kind is null)
        {
            return null;
        }

        AgentToolCategory? category = Enum.TryParse<AgentToolCategory>(row.ToolCategory, ignoreCase: true, out var parsed) ? parsed : null;
        return new CostActivity(row.Sequence, kind.Value, row.CreatedAt, row.ToolUseId, row.ToolName, category, row.ToolInput, row.FilePath, row.ResultLength, row.IsError);
    }
}
