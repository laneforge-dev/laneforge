using Laneforge.App.Costs.Report;

namespace Laneforge.App.Costs.Persistence;

internal static class CostReportSql
{
    public const string Filter = """
        r.occurred_at >= @from AND r.occurred_at < @to
        AND (@repository_id IS NULL OR r.repository_id = @repository_id)
        AND (@agent_id IS NULL OR r.agent_id = @agent_id)
        """;

    public const string Sums = """
        COALESCE(SUM(r.cost_usd), 0.0) AS CostUsd,
        COALESCE(SUM(CASE WHEN r.cost_source = 'estimated' THEN r.cost_usd END), 0.0) AS EstimatedUsd,
        COALESCE(SUM(r.input_tokens + r.cached_input_tokens + r.cache_write_tokens + r.output_tokens), 0) AS Tokens,
        COUNT(DISTINCT r.session_id) AS Sessions
        """;

    public const string Totals = $"""
        SELECT COALESCE(SUM(r.cost_usd), 0.0) AS CostUsd,
               COALESCE(SUM(CASE WHEN r.cost_source = 'estimated' THEN r.cost_usd END), 0.0) AS EstimatedUsd,
               COALESCE(SUM(r.input_tokens + r.cached_input_tokens + r.cache_write_tokens + r.output_tokens), 0) AS Tokens,
               COALESCE(SUM(r.cached_input_tokens), 0) AS CachedInputTokens,
               COALESCE(SUM(CASE WHEN r.cost_usd IS NULL THEN r.input_tokens + r.cached_input_tokens + r.cache_write_tokens + r.output_tokens END), 0) AS UnpricedTokens
        FROM cost_records r WHERE {Filter};
        """;

    public const string ByDay = $"""
        SELECT strftime('%Y-%m-%d', r.occurred_at, @offset) AS Key,
               strftime('%Y-%m-%d', r.occurred_at, @offset) AS Label,
               {Sums}
        FROM cost_records r WHERE {Filter}
        GROUP BY Key ORDER BY Key;
        """;

    public const string ByHour = $"""
        SELECT strftime('%Y-%m-%dT%H', r.occurred_at, @offset) AS Key,
               strftime('%Y-%m-%dT%H', r.occurred_at, @offset) AS Label,
               {Sums}
        FROM cost_records r WHERE {Filter}
        GROUP BY Key ORDER BY Key;
        """;

    public const string ByRepository = $"""
        SELECT r.repository_id AS Key,
               CASE WHEN p.deleted_at IS NULL THEN p.name ELSE p.name || '{CostReportLabels.RemovedSuffix}' END AS Label,
               {Sums}
        FROM cost_records r JOIN repositories p ON p.id = r.repository_id
        WHERE {Filter}
        GROUP BY r.repository_id ORDER BY CostUsd DESC, Key;
        """;

    public const string ByLane = $"""
        SELECT r.lane_id AS Key,
               l.name AS Label,
               {Sums}
        FROM cost_records r JOIN lanes l ON l.id = r.lane_id
        WHERE {Filter}
        GROUP BY r.lane_id ORDER BY CostUsd DESC, Key;
        """;

    public const string ByModel = $"""
        SELECT COALESCE(r.model, '{CostReportLabels.UnknownModel}') AS Key,
               {Sums},
               COALESCE(SUM(r.input_tokens), 0) AS InputTokens,
               COALESCE(SUM(r.cached_input_tokens), 0) AS CachedInputTokens,
               COALESCE(SUM(r.output_tokens), 0) AS OutputTokens
        FROM cost_records r WHERE {Filter}
        GROUP BY Key ORDER BY CostUsd DESC, Key;
        """;

    public const string BySession = $"""
        SELECT r.session_id AS SessionId,
               s.title AS Title,
               s.agent_id AS AgentId,
               s.repository_id AS RepositoryId,
               s.lane_id AS LaneId,
               s.kind AS Kind,
               s.status AS Status,
               s.cwd AS Cwd,
               s.deleted_at AS DeletedAt,
               s.concise_responses AS ConciseResponses,
               s.compact_command_output AS CompactCommandOutput,
               COALESCE(SUM(r.cost_usd), 0.0) AS CostUsd,
               COALESCE(SUM(CASE WHEN r.cost_source = 'estimated' THEN r.cost_usd END), 0.0) AS EstimatedUsd,
               COALESCE(SUM(r.input_tokens + r.cached_input_tokens + r.cache_write_tokens + r.output_tokens), 0) AS Tokens,
               COALESCE((SELECT MAX(e.sequence) FROM agent_events e WHERE e.session_id = r.session_id), 0) AS LastSequence
        FROM cost_records r JOIN agent_sessions s ON s.id = r.session_id
        WHERE {Filter}
        GROUP BY r.session_id ORDER BY CostUsd DESC, SessionId;
        """;

    public const string Lanes = $"""
        SELECT l.id AS LaneId,
               l.repository_id AS RepositoryId,
               p.path AS RepositoryPath,
               p.base_branch AS BaseBranch,
               l.kind AS Kind,
               l.branch AS Branch,
               l.fork_commit AS ForkCommit,
               l.last_head_commit AS LastHeadCommit,
               l.merged_at AS MergedAt,
               l.status AS Status
        FROM lanes l JOIN repositories p ON p.id = l.repository_id
        WHERE l.id IN (SELECT DISTINCT r.lane_id FROM cost_records r WHERE {Filter})
        ORDER BY l.repository_id, l.id;
        """;

    public const string UnpricedModels = $"""
        SELECT DISTINCT r.model AS Model
        FROM cost_records r
        WHERE {Filter} AND r.cost_usd IS NULL AND r.model IS NOT NULL
        ORDER BY Model;
        """;

    public const string Ledger = """
        SELECT CAST(strftime('%s', r.occurred_at) AS INTEGER) / 900 AS Bucket, SUM(r.cost_usd) AS CostUsd
        FROM cost_records r WHERE r.occurred_at >= @from AND r.cost_usd IS NOT NULL
        GROUP BY Bucket;
        """;

    public const string Activity = """
        SELECT e.session_id AS SessionId, e.sequence AS Sequence, e.kind AS Kind, e.created_at AS CreatedAt,
               COALESCE(json_extract(e.payload, '$.call.toolUseId'), json_extract(e.payload, '$.toolUseId')) AS ToolUseId,
               json_extract(e.payload, '$.call.name') AS ToolName,
               json_extract(e.payload, '$.call.category') AS ToolCategory,
               COALESCE(json_extract(e.payload, '$.call.filePath'), json_extract(e.payload, '$.filePath')) AS FilePath,
               CASE WHEN e.kind = 'toolUse' THEN json_extract(e.payload, '$.call.input') END AS ToolInput,
               COALESCE(length(json_extract(e.payload, '$.text')), 0) AS ResultLength,
               COALESCE(json_extract(e.payload, '$.isError'), 0) AS IsError
        FROM agent_events e
        WHERE e.session_id = @session_id AND e.kind IN ('prompt', 'toolUse', 'toolResult', 'fileChange', 'retry')
        ORDER BY e.sequence;
        """;
}
