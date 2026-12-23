namespace Laneforge.App.Costs.Persistence;

internal static class LaneTokensSql
{
    public const string ByLane = """
        SELECT r.lane_id AS LaneId,
               l.repository_id AS RepositoryId,
               p.name AS RepositoryName,
               l.name AS LaneName,
               l.branch AS Branch,
               l.kind AS Kind,
               l.status <> 'ready' OR p.deleted_at IS NOT NULL AS Removed,
               r.agent_id AS AgentId,
               SUM(r.input_tokens + r.cached_input_tokens + r.cache_write_tokens + r.output_tokens) AS Tokens,
               SUM(r.cost_usd) AS CostUsd,
               COALESCE(MAX(r.cost_source = 'estimated'), 0) AS CostEstimated
        FROM cost_records r
        JOIN lanes l ON l.id = r.lane_id
        JOIN repositories p ON p.id = l.repository_id
        WHERE r.occurred_at >= @from AND r.occurred_at < @to
          AND (@agent_id IS NULL OR r.agent_id = @agent_id)
          AND (@repository_id IS NULL OR r.repository_id = @repository_id)
        GROUP BY r.lane_id, r.agent_id
        HAVING Tokens > 0
        ORDER BY Tokens DESC, l.name, r.lane_id, r.agent_id;
        """;
}
