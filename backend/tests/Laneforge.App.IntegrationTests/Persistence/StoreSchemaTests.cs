using System.Globalization;
using System.Text.RegularExpressions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Persistence;
using Laneforge.Testing.Store;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class StoreSchemaTests : IAsyncLifetime
{
    private TestStore _store = null!;

    public async ValueTask InitializeAsync() => _store = await TestStore.CreateAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync() => await _store.DisposeAsync();

    [Fact]
    public void Migrated_schema_matches_the_store_model()
    {
        using var connection = Database.Open(_store.DataRoot);

        Describe(connection).Should().BeEquivalentTo(Expected());
    }

    [Fact]
    public void No_table_uses_autoincrement()
    {
        using var connection = Database.Open(_store.DataRoot);

        connection.ReadStrings("SELECT name FROM sqlite_schema WHERE type = 'table' AND sql LIKE '%AUTOINCREMENT%' ORDER BY name;")
            .Should().BeEmpty();
    }

    [Fact]
    public void Installation_allows_only_the_singleton_row()
    {
        using var connection = Database.Open(_store.DataRoot);

        var act = () => connection.Execute("INSERT INTO installation (singleton, instance_id) VALUES (2, 'x');");

        act.Should().Throw<Exception>().Which.Message.Should().Contain("CHECK constraint failed");
    }

    [Fact]
    public async Task Lane_names_are_unique_except_for_deleted_lanes_and_one_main_lane_per_repository()
    {
        await using var harness = Laneforge.Testing.Hosting.AppHarness.Create().Build();
        await harness.InitializeAsync();
        var repository = Seed.Repository();
        await harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "feature", LaneStatus.Deleted));
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "feature"));
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "main", kind: LaneKind.Main));
        });

        var duplicateName = () => harness.CommitAsync(work => work.Store.Lanes.Add(Seed.Lane(repository.Id, "feature")));
        var secondMain = () => harness.CommitAsync(work => work.Store.Lanes.Add(Seed.Lane(repository.Id, "other", kind: LaneKind.Main)));

        (await duplicateName.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreConflict);
        (await secondMain.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreConflict);
        (await harness.ReadAsync(store => store.Lanes.Count())).Should().Be(3);
    }

    private static List<string> Expected()
    {
        var tables = StoreModel.Tables.ToDictionary(static table => table.Entity);
        var rows = new List<string>();
        foreach (var table in StoreModel.Tables)
        {
            var columns = table.Columns.ToDictionary(static column => column.Property, static column => column.Column);
            rows.Add($"table {table.Name}");
            foreach (var column in table.Columns)
            {
                var keyPosition = table.Key.ToList().IndexOf(column.Property) + 1;
                rows.Add($"column {table.Name}.{column.Column} {column.Type} notnull={(column.IsNullable ? 0 : 1)} pk={keyPosition}");
            }

            foreach (var index in table.Indexes)
            {
                rows.Add($"index {table.Name}.{index.Name} ({string.Join(",", index.Properties.Select(property => columns[property]))}) unique={(index.IsUnique ? 1 : 0)} where={index.Filter}");
            }

            foreach (var key in table.ForeignKeys)
            {
                var principal = tables[key.Principal];
                var principalKey = principal.Columns.Single(column => column.Property == principal.Key.Single()).Column;
                rows.Add($"foreign-key {table.Name}.{columns[key.Property]} -> {principal.Name}.{principalKey} on-delete={OnDelete(key.OnDelete)}");
            }

            foreach (var check in table.Checks)
            {
                rows.Add($"check {table.Name}.{check.Name} {check.Sql}");
            }
        }

        return rows;
    }

    private static List<string> Describe(LaneforgeConnection connection)
    {
        var rows = new List<string>();
        foreach (var table in connection.ReadStrings("SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name <> 'schema_history';"))
        {
            rows.Add($"table {table}");
            rows.AddRange(connection.ReadStrings(
                $"SELECT 'column {table}.' || name || ' ' || type || ' notnull=' || \"notnull\" || ' pk=' || pk FROM pragma_table_info('{table}');"));
            rows.AddRange(connection.ReadStrings(
                $"""
                 SELECT 'index {table}.' || l.name
                        || ' (' || (SELECT group_concat(name, ',') FROM (SELECT name FROM pragma_index_info(l.name) ORDER BY seqno)) || ')'
                        || ' unique=' || l."unique"
                        || ' where=' || CASE WHEN l.partial = 1 THEN substr(s.sql, instr(s.sql, ' WHERE ') + 7) ELSE '' END
                 FROM pragma_index_list('{table}') l JOIN sqlite_schema s ON s.name = l.name
                 WHERE l.origin = 'c';
                 """));
            rows.AddRange(connection.ReadStrings(
                $"SELECT 'foreign-key {table}.' || \"from\" || ' -> ' || \"table\" || '.' || \"to\" || ' on-delete=' || on_delete FROM pragma_foreign_key_list('{table}');"));
            var sql = connection.ReadStrings($"SELECT sql FROM sqlite_schema WHERE type = 'table' AND name = '{table}';").Single();
            foreach (Match check in Regex.Matches(sql, "CONSTRAINT \"(?<name>[^\"]+)\" CHECK \\((?<sql>.*)\\)"))
            {
                rows.Add($"check {table}.{check.Groups["name"].Value} {check.Groups["sql"].Value}");
            }
        }

        return rows;
    }

    private static string OnDelete(object value) => Convert.ToInt32(value, CultureInfo.InvariantCulture) switch
    {
        0 => "RESTRICT",
        1 => "CASCADE",
        2 => "SET NULL",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
    };
}
