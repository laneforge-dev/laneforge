using Laneforge.Core.Store.Sqlite;
using SQLite.Framework;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class BaselineScriptTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-baseline-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task BaselineScript_Should_MatchCurrentSchema()
    {
        Directory.CreateDirectory(_root);
        var currentPath = Path.Combine(_root, "current.db");
        var baselinePath = Path.Combine(_root, "baseline.db");
        using var current = Open(currentPath);
        LaneforgeSchema.Apply(current);
        using var baseline = Open(baselinePath);
        var script = await File.ReadAllTextAsync(FindBaselineScript(), TestContext.Current.CancellationToken);
        baseline.Execute(script);

        ReadSchema(baseline).Should().BeEquivalentTo(ReadSchema(current), options => options.WithStrictOrdering());
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static SQLiteDatabase Open(string path) =>
        new(new SQLiteOptionsBuilder(path).UseForeignKeys().Build());

    private static IReadOnlyList<TableSchema> ReadSchema(SQLiteDatabase database) =>
        database.Query<NameRow>(
                "SELECT name AS Name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;")
            .Select(table => new TableSchema(
                table.Name,
                database.Query<TableInfoRow>($"SELECT name AS \"Name\", type AS \"Type\", \"notnull\" AS \"NotNull\", dflt_value AS \"DefaultValue\", pk AS \"PrimaryKey\" FROM pragma_table_info('{table.Name}');")
                    .Select(static column => new ColumnSchema(
                        column.Name,
                        column.Type,
                        column.NotNull,
                        column.DefaultValue,
                        column.PrimaryKey))
                    .ToArray(),
                database.Query<IndexListRow>($"SELECT name AS \"Name\", \"unique\" AS \"Unique\", partial AS \"Partial\" FROM pragma_index_list('{table.Name}');")
                    .Select(index => new IndexSchema(
                        index.Unique,
                        database.Query<IndexInfoRow>($"SELECT seqno AS \"Sequence\", name AS \"Name\" FROM pragma_index_info('{index.Name}');")
                            .OrderBy(static column => column.Sequence)
                            .Select(static column => column.Name)
                            .ToArray(),
                        index.Partial))
                    .OrderBy(static index => string.Join('|', index.Columns), StringComparer.Ordinal)
                    .ToArray(),
                database.Query<ForeignKeyRow>($"SELECT \"table\" AS \"Table\", \"from\" AS \"From\", \"to\" AS \"To\", on_update AS \"OnUpdate\", on_delete AS \"OnDelete\" FROM pragma_foreign_key_list('{table.Name}');")
                    .Select(static key => new ForeignKeySchema(
                        key.From,
                        key.Table,
                        key.To,
                        key.OnUpdate,
                        key.OnDelete))
                    .OrderBy(static key => key.From, StringComparer.Ordinal)
                    .ToArray()))
            .ToArray();

    private static string FindBaselineScript()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
        {
            var scripts = Path.Combine(directory.FullName, "tools", "Laneforge.Migrations", "Scripts");
            if (Directory.Exists(scripts))
            {
                return Directory.EnumerateFiles(scripts, "*_Baseline.sql").Single();
            }

            scripts = Path.Combine(directory.FullName, "backend", "tools", "Laneforge.Migrations", "Scripts");
            if (Directory.Exists(scripts))
            {
                return Directory.EnumerateFiles(scripts, "*_Baseline.sql").Single();
            }
        }

        throw new FileNotFoundException("Baseline migration script was not found.");
    }

    private sealed class NameRow { public string Name { get; set; } = ""; }
    private sealed class TableInfoRow
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public int NotNull { get; set; }
        public string? DefaultValue { get; set; }
        public int PrimaryKey { get; set; }
    }
    private sealed class IndexListRow
    {
        public string Name { get; set; } = "";
        public int Unique { get; set; }
        public int Partial { get; set; }
    }
    private sealed class IndexInfoRow
    {
        public int Sequence { get; set; }
        public string Name { get; set; } = "";
    }
    private sealed class ForeignKeyRow
    {
        public string Table { get; set; } = "";
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public string OnUpdate { get; set; } = "";
        public string OnDelete { get; set; } = "";
    }

    private sealed record TableSchema(
        string Name,
        IReadOnlyList<ColumnSchema> Columns,
        IReadOnlyList<IndexSchema> Indexes,
        IReadOnlyList<ForeignKeySchema> ForeignKeys);
    private sealed record ColumnSchema(string Name, string Type, int NotNull, string? DefaultValue, int PrimaryKey);
    private sealed record IndexSchema(int Unique, IReadOnlyList<string> Columns, int Partial);
    private sealed record ForeignKeySchema(string From, string Table, string To, string OnUpdate, string OnDelete);
}
