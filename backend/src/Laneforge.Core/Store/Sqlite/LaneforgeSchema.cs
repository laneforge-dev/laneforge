using SQLite.Framework;
using SQLite.Framework.Extensions;

namespace Laneforge.Core.Store.Sqlite;

internal static class LaneforgeSchema
{
    private const string ResolvedPendingInputs = """
        CREATE TABLE resolved_pending_inputs (
            id TEXT NOT NULL PRIMARY KEY,
            session_id TEXT NOT NULL REFERENCES agent_sessions (id) ON DELETE CASCADE,
            kind TEXT NOT NULL,
            source TEXT NOT NULL,
            status TEXT NOT NULL,
            decision TEXT NULL,
            title TEXT NOT NULL,
            detail TEXT NULL,
            reason TEXT NULL,
            tool_name TEXT NULL,
            is_subagent INTEGER NOT NULL DEFAULT 0,
            created_at TEXT NOT NULL,
            resolved_at TEXT NOT NULL
        );

        CREATE INDEX ix_resolved_pending_inputs_resolved_at ON resolved_pending_inputs (resolved_at);
        """;

    private const string MediaTables = """
        CREATE TABLE attachments (
            id TEXT NOT NULL PRIMARY KEY,
            session_id TEXT NULL REFERENCES agent_sessions (id) ON DELETE CASCADE,
            blob_key TEXT NOT NULL,
            name TEXT NOT NULL,
            media_type TEXT NOT NULL,
            size_bytes INTEGER NOT NULL,
            created_at TEXT NOT NULL,
            committed_at TEXT NULL
        );

        CREATE INDEX ix_attachments_session_id ON attachments (session_id);

        CREATE INDEX ix_attachments_blob_key ON attachments (blob_key);

        CREATE TABLE session_media (
            id TEXT NOT NULL PRIMARY KEY,
            session_id TEXT NOT NULL REFERENCES agent_sessions (id) ON DELETE CASCADE,
            kind TEXT NOT NULL,
            sources INTEGER NOT NULL,
            name TEXT NOT NULL,
            media_type TEXT NOT NULL,
            size_bytes INTEGER NULL,
            blob_key TEXT NULL,
            path TEXT NULL,
            caption TEXT NULL,
            event_sequence INTEGER NOT NULL,
            created_at TEXT NOT NULL,
            updated_at TEXT NOT NULL,
            UNIQUE (session_id, blob_key),
            UNIQUE (session_id, path)
        );

        CREATE INDEX ix_session_media_session_sequence ON session_media (session_id, event_sequence);

        CREATE INDEX ix_session_media_blob_key ON session_media (blob_key);
        """;

    private const string LiveMessages = """
        CREATE TABLE live_messages (
            id TEXT NOT NULL PRIMARY KEY,
            session_id TEXT NOT NULL REFERENCES agent_sessions (id) ON DELETE CASCADE,
            text TEXT NOT NULL,
            attachment_ids TEXT NOT NULL,
            state TEXT NOT NULL,
            created_at TEXT NOT NULL,
            updated_at TEXT NOT NULL
        );

        CREATE INDEX ix_live_messages_session_state ON live_messages (session_id, state);

        CREATE INDEX ix_live_messages_state ON live_messages (state);
        """;

    private const string UsageLimitSnapshots = """
        CREATE TABLE usage_limit_snapshots (
            provider TEXT NOT NULL PRIMARY KEY,
            payload TEXT NOT NULL,
            fetched_at TEXT NOT NULL
        );
        """;

    private const string LaneDeletionTables = """
        CREATE TABLE lane_deletions (
            id TEXT NOT NULL PRIMARY KEY,
            repository_id TEXT NOT NULL REFERENCES repositories (id) ON DELETE CASCADE,
            lane_id TEXT NOT NULL,
            worktree_path TEXT NULL,
            branch TEXT NULL,
            remove_worktree INTEGER NOT NULL DEFAULT 0,
            remove_agent_files INTEGER NOT NULL DEFAULT 0,
            requested_at TEXT NOT NULL,
            UNIQUE (repository_id, lane_id)
        );

        CREATE TABLE deleted_sessions (
            id TEXT NOT NULL PRIMARY KEY,
            vendor TEXT NOT NULL,
            external_session_id TEXT NOT NULL,
            deleted_at TEXT NOT NULL,
            UNIQUE (vendor, external_session_id)
        );

        CREATE TABLE deleted_session_costs (
            id TEXT NOT NULL PRIMARY KEY,
            repository_id TEXT NULL REFERENCES repositories (id) ON DELETE SET NULL,
            vendor TEXT NOT NULL,
            title TEXT NULL,
            cwd TEXT NOT NULL,
            created_at TEXT NOT NULL,
            deleted_at TEXT NOT NULL
        );

        CREATE TABLE deleted_usage_events (
            id TEXT NOT NULL PRIMARY KEY,
            session_id TEXT NOT NULL REFERENCES deleted_session_costs (id) ON DELETE CASCADE,
            payload TEXT NOT NULL,
            created_at TEXT NOT NULL
        );

        CREATE INDEX ix_deleted_usage_events_created_at ON deleted_usage_events (created_at);
        """;

    private const string Schema = $"""
        CREATE TABLE installation (
            singleton INTEGER NOT NULL PRIMARY KEY CHECK (singleton = 1),
            instance_id TEXT NOT NULL UNIQUE
        );

        CREATE TABLE repositories (
            id TEXT NOT NULL PRIMARY KEY,
            path TEXT NOT NULL UNIQUE,
            name TEXT NOT NULL,
            base_branch TEXT NOT NULL,
            registered_at TEXT NOT NULL
        );

        CREATE TABLE lanes (
            id TEXT NOT NULL PRIMARY KEY,
            repository_id TEXT NOT NULL REFERENCES repositories (id) ON DELETE CASCADE,
            name TEXT NOT NULL,
            branch TEXT NOT NULL,
            worktree_path TEXT NOT NULL,
            created_at TEXT NOT NULL,
            fork_commit TEXT NULL,
            last_head_commit TEXT NULL,
            merged_at TEXT NULL,
            archived_at TEXT NULL,
            UNIQUE (repository_id, name)
        );

        {LaneDeletionTables}

        CREATE TABLE agent_sessions (
            id TEXT NOT NULL PRIMARY KEY,
            kind TEXT NOT NULL,
            vendor TEXT NOT NULL,
            repository_id TEXT NULL REFERENCES repositories (id) ON DELETE SET NULL,
            lane_id TEXT NULL REFERENCES lanes (id) ON DELETE SET NULL,
            external_session_id TEXT NULL,
            cwd TEXT NOT NULL,
            mode TEXT NULL,
            status TEXT NOT NULL,
            title TEXT NULL,
            total_cost_usd REAL NULL,
            created_at TEXT NOT NULL,
            updated_at TEXT NOT NULL,
            cost_estimated INTEGER NOT NULL DEFAULT 0,
            concise_responses INTEGER NOT NULL DEFAULT 0,
            compact_command_output INTEGER NOT NULL DEFAULT 0,
            archived_at TEXT NULL,
            last_verification_command TEXT NULL,
            last_verification_passed INTEGER NULL,
            last_verification_at TEXT NULL,
            revision INTEGER NOT NULL DEFAULT 0,
            last_response_sequence INTEGER NULL,
            reviewed_sequence INTEGER NULL,
            lane_deletion_id TEXT NULL REFERENCES lane_deletions (id) ON DELETE SET NULL,
            UNIQUE (vendor, external_session_id)
        );

        CREATE INDEX ix_agent_sessions_repository_id ON agent_sessions (repository_id);

        CREATE INDEX ix_agent_sessions_lane_id ON agent_sessions (lane_id);

        CREATE TABLE agent_events (
            id INTEGER NOT NULL PRIMARY KEY,
            session_id TEXT NOT NULL REFERENCES agent_sessions (id) ON DELETE CASCADE,
            sequence INTEGER NOT NULL,
            kind TEXT NOT NULL,
            payload TEXT NOT NULL,
            created_at TEXT NOT NULL,
            UNIQUE (session_id, sequence)
        );

        CREATE INDEX ix_agent_events_kind_created_at ON agent_events (kind, created_at);

        CREATE TABLE observed_log_cursors (
            path TEXT NOT NULL PRIMARY KEY,
            session_id TEXT NOT NULL REFERENCES agent_sessions (id) ON DELETE CASCADE,
            offset INTEGER NOT NULL,
            length INTEGER NOT NULL,
            updated_at TEXT NOT NULL,
            boundary_hash TEXT NULL
        );

        CREATE INDEX ix_observed_log_cursors_session_id ON observed_log_cursors (session_id);

        CREATE TABLE settings (
            key TEXT NOT NULL PRIMARY KEY,
            value TEXT NOT NULL
        );

        {ResolvedPendingInputs}

        {UsageLimitSnapshots}

        {MediaTables}

        {LiveMessages}
        """;

    private const string NextUserTable =
        "SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' LIMIT 1;";

    public const int LatestVersion = 15;

    public static void Apply(SQLiteDatabase database)
    {
        if (database.Pragmas.UserVersion == LatestVersion)
        {
            return;
        }

        database.Execute("PRAGMA foreign_keys = OFF;");
        try
        {
            using var transaction = database.BeginTransaction();
            while (database.ExecuteScalar<string>(NextUserTable) is { } table)
            {
                database.Execute($"DROP TABLE \"{table.Replace("\"", "\"\"", StringComparison.Ordinal)}\";");
            }

            database.Execute(Schema);
            database.Execute(
                "INSERT INTO installation (singleton, instance_id) VALUES (1, @instance_id);",
                new SQLiteParameter { Name = "@instance_id", Value = SqliteValues.FromGuid(Guid.NewGuid()) });
            database.Pragmas.UserVersion = LatestVersion;
            transaction.Commit();
        }
        finally
        {
            database.Execute("PRAGMA foreign_keys = ON;");
        }
    }
}
