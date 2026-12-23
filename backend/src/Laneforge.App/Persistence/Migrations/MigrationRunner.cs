using Laneforge.App.Persistence.Connections;
using SQLite.Framework;

namespace Laneforge.App.Persistence.Migrations;

[SingletonService]
internal sealed partial class MigrationRunner(
    LaneforgeConnectionFactory connections,
    MigrationScripts scripts,
    TimeProvider time,
    ILogger<MigrationRunner> logger)
{
    private const string CreateHistory = """
        CREATE TABLE IF NOT EXISTS schema_history (
            file TEXT NOT NULL PRIMARY KEY,
            started_at TEXT NOT NULL,
            finished_at TEXT NULL
        );
        """;

    public Task RunAsync(CancellationToken cancellationToken)
    {
        DiscardLegacyDatabase();
        using var connection = connections.Open();
        connection.Execute(CreateHistory);
        var applied = ReadApplied(connection);
        ThrowIfUnknown(applied);
        foreach (var script in scripts.All)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!applied.Contains(script.File))
            {
                Apply(connection, script);
                LogApplied(script.File);
            }
        }

        return Task.CompletedTask;
    }

    public void EnsureCurrent()
    {
        if (!File.Exists(connections.DatabasePath))
        {
            throw Pending();
        }

        using var connection = connections.Open();
        if (!HasHistory(connection))
        {
            throw Pending();
        }

        var applied = ReadApplied(connection);
        if (PredatesBaseline(applied))
        {
            throw Pending();
        }

        ThrowIfUnknown(applied);
        foreach (var script in scripts.All)
        {
            if (!applied.Contains(script.File))
            {
                throw StoreSchemaException.Pending(script.File);
            }
        }
    }

    private StoreSchemaException Pending() =>
        StoreSchemaException.Pending(scripts.All.Count > 0 ? scripts.All[0].File : "schema_history");

    private void Apply(LaneforgeConnection connection, MigrationScript script)
    {
        connection.Execute("PRAGMA foreign_keys = OFF;");
        try
        {
            using var transaction = connection.BeginImmediate();
            InsertStarted(connection, script.File, time.GetUtcNow());
            foreach (var statement in MigrationStatements.Split(script.Sql))
            {
                connection.Execute(statement);
            }

            ThrowIfForeignKeyViolations(connection, script.File);
            MarkFinished(connection, script.File, time.GetUtcNow());
            transaction.Commit();
        }
        finally
        {
            connection.Execute("PRAGMA foreign_keys = ON;");
        }
    }

    private bool PredatesBaseline(HashSet<string> applied)
    {
        if (applied.Count == 0 || scripts.All.Count == 0)
        {
            return false;
        }

        var baseline = scripts.All[0].File;
        foreach (var file in applied)
        {
            if (StringComparer.Ordinal.Compare(file, baseline) >= 0)
            {
                return false;
            }
        }

        return true;
    }

    private static HashSet<string> ReadApplied(LaneforgeConnection connection) =>
        new(connection.ReadStrings("SELECT file FROM schema_history WHERE finished_at IS NOT NULL;"), StringComparer.Ordinal);

    private static bool HasHistory(LaneforgeConnection connection) =>
        connection.ReadInt64("SELECT count(*) FROM sqlite_schema WHERE type = 'table' AND name = 'schema_history';") > 0;

    private void ThrowIfUnknown(HashSet<string> applied)
    {
        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var script in scripts.All)
        {
            known.Add(script.File);
        }

        foreach (var file in applied)
        {
            if (!known.Contains(file))
            {
                throw StoreSchemaException.Unknown(file);
            }
        }
    }

    private static void InsertStarted(LaneforgeConnection connection, string file, DateTimeOffset now) =>
        connection.Execute(
            "INSERT INTO schema_history (file, started_at, finished_at) VALUES (@file, @now, NULL) ON CONFLICT (file) DO UPDATE SET started_at = excluded.started_at, finished_at = NULL;",
            new SQLiteParameter { Name = "@file", Value = file },
            new SQLiteParameter { Name = "@now", Value = SqliteValues.FromTimestamp(now) });

    private static void MarkFinished(LaneforgeConnection connection, string file, DateTimeOffset now) =>
        connection.Execute(
            "UPDATE schema_history SET finished_at = @now WHERE file = @file;",
            new SQLiteParameter { Name = "@file", Value = file },
            new SQLiteParameter { Name = "@now", Value = SqliteValues.FromTimestamp(now) });

    private static void ThrowIfForeignKeyViolations(LaneforgeConnection connection, string file)
    {
        var violations = connection.ReadStrings("SELECT \"table\" FROM pragma_foreign_key_check;");
        if (violations.Count > 0)
        {
            throw new InvalidOperationException($"Migration '{file}' leaves foreign key violations in table '{violations[0]}'.");
        }
    }

    private void DiscardLegacyDatabase()
    {
        var path = connections.DatabasePath;
        if (!File.Exists(path))
        {
            return;
        }

        bool legacy;
        using (var probe = connections.Open())
        {
            var userTables = probe.ReadInt64("SELECT count(*) FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%';");
            legacy = HasHistory(probe)
                ? PredatesBaseline(ReadApplied(probe))
                : userTables > 0;
        }

        if (!legacy)
        {
            return;
        }

        File.Delete(path);
        File.Delete(path + "-wal");
        File.Delete(path + "-shm");
        LogLegacyDiscarded(path);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applied database migration {File}")]
    private partial void LogApplied(string file);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Discarded database {Path} from a Laneforge version without schema history or with migrations older than the baseline")]
    private partial void LogLegacyDiscarded(string path);
}
