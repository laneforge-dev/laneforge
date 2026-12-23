using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence.Migrations;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;
using Microsoft.Extensions.Logging;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class MigrationRunnerTests : IDisposable
{
    private const string Parent = """
        CREATE TABLE parent (id INTEGER NOT NULL PRIMARY KEY);
        CREATE TABLE child (id INTEGER NOT NULL PRIMARY KEY, parent_id INTEGER NOT NULL REFERENCES parent (id) ON DELETE CASCADE);
        INSERT INTO parent (id) VALUES (1);
        INSERT INTO child (id, parent_id) VALUES (10, 1);
        """;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "migrations", Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _time = new(Seed.Now);
    private readonly RecordingLogger<MigrationRunner> _logger = new();

    public void Dispose() => TestDirectory.Delete(_root);

    [Fact]
    public async Task Empty_database_gets_all_scripts_with_both_timestamps()
    {
        var scripts = new MigrationScripts();

        await Runner(scripts).RunAsync(TestContext.Current.CancellationToken);

        using var connection = Database.Open(_root);
        connection.ReadStrings("SELECT file FROM schema_history WHERE started_at IS NOT NULL AND finished_at IS NOT NULL ORDER BY file;")
            .Should().Equal(scripts.All.Select(script => script.File));
        scripts.All[0].File.Should().EndWith("_Initial.sql");
    }

    [Fact]
    public async Task Second_run_applies_nothing()
    {
        var scripts = Scripts(("001_parent.sql", Parent));
        await Runner(scripts).RunAsync(TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromHours(1));

        await Runner(scripts).RunAsync(TestContext.Current.CancellationToken);

        using var connection = Database.Open(_root);
        connection.ReadStrings("SELECT started_at FROM schema_history;").Should().Equal("2026-01-01T00:00:00.0000000+00:00");
        connection.ReadInt64("SELECT count(*) FROM child;").Should().Be(1);
    }

    [Fact]
    public async Task Unknown_file_in_history_throws_unknown()
    {
        await Runner(Scripts(("001_parent.sql", Parent), ("002_more.sql", "CREATE TABLE more (id INTEGER);"))).RunAsync(TestContext.Current.CancellationToken);

        var act = () => Runner(Scripts(("001_parent.sql", Parent))).RunAsync(TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<StoreSchemaException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreSchemaUnknown);
    }

    [Fact]
    public async Task EnsureCurrent_on_a_database_missing_the_last_script_throws_pending()
    {
        await Runner(Scripts(("001_parent.sql", Parent))).RunAsync(TestContext.Current.CancellationToken);

        var act = () => Runner(Scripts(("001_parent.sql", Parent), ("002_more.sql", "CREATE TABLE more (id INTEGER);"))).EnsureCurrent();

        act.Should().Throw<StoreSchemaException>().Which.ErrorCode.Should().Be(ErrorCodes.StoreSchemaPending);
    }

    [Fact]
    public async Task Script_with_a_foreign_key_violation_rolls_back_without_history()
    {
        var scripts = Scripts(
            ("001_parent.sql", Parent),
            ("002_orphan.sql", "INSERT INTO child (id, parent_id) VALUES (11, 99);"));

        var act = () => Runner(scripts).RunAsync(TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>();
        using var connection = Database.Open(_root);
        connection.ReadStrings("SELECT file FROM schema_history;").Should().Equal("001_parent.sql");
        connection.ReadInt64("SELECT count(*) FROM child;").Should().Be(1);
    }

    [Fact]
    public async Task Table_rebuild_does_not_cascade_delete_child_rows()
    {
        var scripts = Scripts(
            ("001_parent.sql", Parent),
            ("002_rebuild.sql", """
                CREATE TABLE parent_new (id INTEGER NOT NULL PRIMARY KEY, name TEXT NOT NULL DEFAULT '');
                INSERT INTO parent_new (id) SELECT id FROM parent;
                DROP TABLE parent;
                ALTER TABLE parent_new RENAME TO parent;
                """));

        await Runner(scripts).RunAsync(TestContext.Current.CancellationToken);

        using var connection = Database.Open(_root);
        connection.ReadInt64("SELECT count(*) FROM child;").Should().Be(1);
    }

    [Fact]
    public async Task Legacy_database_without_history_is_discarded()
    {
        using (var connection = Database.Open(_root))
        {
            connection.Execute("CREATE TABLE legacy (id INTEGER);");
        }

        await Runner(Scripts(("001_parent.sql", Parent))).RunAsync(TestContext.Current.CancellationToken);

        using var reopened = Database.Open(_root);
        reopened.ReadInt64("SELECT count(*) FROM sqlite_schema WHERE name = 'legacy';").Should().Be(0);
        reopened.ReadInt64("SELECT count(*) FROM schema_history;").Should().Be(1);
        _logger.Levels.Should().Contain(LogLevel.Warning);
    }

    [Fact]
    public async Task Database_with_history_is_never_discarded()
    {
        var scripts = Scripts(("001_parent.sql", Parent));
        await Runner(scripts).RunAsync(TestContext.Current.CancellationToken);
        using (var connection = Database.Open(_root))
        {
            connection.Execute("CREATE TABLE keep (id INTEGER);");
        }

        await Runner(scripts).RunAsync(TestContext.Current.CancellationToken);

        using var reopened = Database.Open(_root);
        reopened.ReadInt64("SELECT count(*) FROM sqlite_schema WHERE name = 'keep';").Should().Be(1);
        _logger.Levels.Should().NotContain(LogLevel.Warning);
    }

    [Fact]
    public async Task Database_with_only_migrations_older_than_the_baseline_is_rebuilt()
    {
        await Runner(Scripts(("001_parent.sql", Parent), ("002_more.sql", "CREATE TABLE more (id INTEGER);"))).RunAsync(TestContext.Current.CancellationToken);

        await Runner(Scripts(("003_initial.sql", "CREATE TABLE fresh (id INTEGER);"))).RunAsync(TestContext.Current.CancellationToken);

        using var reopened = Database.Open(_root);
        reopened.ReadStrings("SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;")
            .Should().Equal("fresh", "schema_history");
        reopened.ReadStrings("SELECT file FROM schema_history;").Should().Equal("003_initial.sql");
        _logger.Levels.Should().Contain(LogLevel.Warning);
    }

    [Fact]
    public async Task EnsureCurrent_on_a_database_older_than_the_baseline_throws_pending()
    {
        await Runner(Scripts(("001_parent.sql", Parent))).RunAsync(TestContext.Current.CancellationToken);

        var act = () => Runner(Scripts(("002_initial.sql", "CREATE TABLE fresh (id INTEGER);"))).EnsureCurrent();

        act.Should().Throw<StoreSchemaException>().Which.ErrorCode.Should().Be(ErrorCodes.StoreSchemaPending);
    }

    [Fact]
    public async Task Database_with_the_baseline_and_an_unknown_newer_migration_is_kept()
    {
        await Runner(Scripts(("001_parent.sql", Parent), ("002_more.sql", "CREATE TABLE more (id INTEGER);"))).RunAsync(TestContext.Current.CancellationToken);

        var act = () => Runner(Scripts(("001_parent.sql", Parent))).RunAsync(TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<StoreSchemaException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreSchemaUnknown);
        using var reopened = Database.Open(_root);
        reopened.ReadInt64("SELECT count(*) FROM child;").Should().Be(1);
        _logger.Levels.Should().NotContain(LogLevel.Warning);
    }

    private MigrationRunner Runner(MigrationScripts scripts) =>
        new(Database.Connections(_root), scripts, _time, _logger);

    private static MigrationScripts Scripts(params (string File, string Sql)[] scripts) =>
        new([.. scripts.Select(script => new MigrationScript(script.File, script.Sql))]);
}
