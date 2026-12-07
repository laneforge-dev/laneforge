using System.Globalization;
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

    private const string UsageLimitSnapshots = """
        CREATE TABLE usage_limit_snapshots (
            provider TEXT NOT NULL PRIMARY KEY,
            payload TEXT NOT NULL,
            fetched_at TEXT NOT NULL
        );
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
            UNIQUE (repository_id, name)
        );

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
        """;

    private const string UpgradeFromVersion8 = $"""
        ALTER TABLE agent_sessions ADD COLUMN archived_at TEXT NULL;
        ALTER TABLE agent_sessions ADD COLUMN last_verification_command TEXT NULL;
        ALTER TABLE agent_sessions ADD COLUMN last_verification_passed INTEGER NULL;
        ALTER TABLE agent_sessions ADD COLUMN last_verification_at TEXT NULL;

        {ResolvedPendingInputs}
        """;

    private const string UpgradeFromVersion9 = """
        ALTER TABLE agent_sessions ADD COLUMN revision INTEGER NOT NULL DEFAULT 0;
        """;

    private const string UpgradeFromVersion10 = """
        ALTER TABLE agent_sessions ADD COLUMN last_response_sequence INTEGER NULL;
        ALTER TABLE agent_sessions ADD COLUMN reviewed_sequence INTEGER NULL;
        DELETE FROM resolved_pending_inputs WHERE kind = 'Idle';
        """;

    private const int Version8 = 8;

    private const int Version9 = 9;

    private const int Version10 = 10;

    private const int Version11 = 11;

    public const int LatestVersion = 12;

    public static void Apply(SQLiteDatabase database)
    {
        var currentVersion = database.Pragmas.UserVersion;
        if (currentVersion == LatestVersion)
        {
            return;
        }

        if (currentVersion is Version8 or Version9 or Version10 or Version11)
        {
            using var upgrade = database.BeginTransaction();
            if (currentVersion == Version8)
            {
                database.Execute(UpgradeFromVersion8);
            }

            if (currentVersion is Version8 or Version9)
            {
                database.Execute(UpgradeFromVersion9);
            }

            if (currentVersion is Version8 or Version9 or Version10)
            {
                database.Execute(UpgradeFromVersion10);
            }

            database.Execute(UsageLimitSnapshots);
            database.Pragmas.UserVersion = LatestVersion;
            upgrade.Commit();
            return;
        }

        if (currentVersion != 0 || !IsEmpty(database))
        {
            throw new InvalidOperationException(
                $"Database schema version {currentVersion.ToString(CultureInfo.InvariantCulture)} is not supported. " +
                $"Expected {LatestVersion.ToString(CultureInfo.InvariantCulture)}.");
        }

        using var transaction = database.BeginTransaction();
        database.Execute(Schema);
        database.Execute(
            "INSERT INTO installation (singleton, instance_id) VALUES (1, @instance_id);",
            new SQLiteParameter { Name = "@instance_id", Value = SqliteValues.FromGuid(Guid.NewGuid()) });
        database.Pragmas.UserVersion = LatestVersion;
        transaction.Commit();
    }

    private static bool IsEmpty(SQLiteDatabase database) =>
        database.ExecuteScalar<long>("SELECT COUNT(*) FROM sqlite_schema WHERE name NOT LIKE 'sqlite_%';") == 0;
}
