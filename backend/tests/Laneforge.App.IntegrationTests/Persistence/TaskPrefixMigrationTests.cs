using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence.Migrations;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class TaskPrefixMigrationTests : IDisposable
{
    private const string WithPrefix = "11111111-1111-1111-1111-111111111111";
    private const string WithoutPrefix = "22222222-2222-2222-2222-222222222222";
    private const string Removed = "33333333-3333-3333-3333-333333333333";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "task-prefix-migration", Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _time = new(Seed.Now);

    public void Dispose() => TestDirectory.Delete(_root);

    [Fact]
    public async Task Existing_prefixes_become_the_single_default_and_tasks_keep_their_numbers()
    {
        var scripts = new MigrationScripts();
        await Runner(new MigrationScripts([scripts.All[0]])).RunAsync(TestContext.Current.CancellationToken);
        using (var connection = Database.Open(_root))
        {
            connection.Execute($"""
                INSERT INTO repositories (id, path, name, base_branch, registered_at, deleted_at, task_prefix, next_task_number) VALUES
                    ('{WithPrefix}', '/web', 'web', 'main', '2026-01-01T00:00:00.0000000+00:00', NULL, 'WEB', 13),
                    ('{WithoutPrefix}', '/site', 'site', 'main', '2026-01-01T00:00:00.0000000+00:00', NULL, NULL, 1),
                    ('{Removed}', '/old', 'old', 'main', '2026-01-01T00:00:00.0000000+00:00', '2026-01-02T00:00:00.0000000+00:00', 'WEB', 4);
                INSERT INTO tasks (id, repository_id, number, title, description, status, priority, rank, revision, created_at, updated_at, status_changed_at) VALUES
                    ('aaaaaaaa-0000-0000-0000-000000000001', '{WithPrefix}', 12, 'Web', '', 'backlog', 'none', 'a', 1, '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00'),
                    ('aaaaaaaa-0000-0000-0000-000000000002', '{Removed}', 3, 'Old', '', 'backlog', 'none', 'b', 1, '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00');
                """);
        }

        await Runner(scripts).RunAsync(TestContext.Current.CancellationToken);

        using var migrated = Database.Open(_root);
        migrated.ReadStrings("SELECT repository_id || ':' || prefix || ':' || position || ':' || is_default || ':' || next_number FROM repository_task_prefixes;")
            .Should().Equal($"{WithPrefix}:WEB:0:1:13");
        migrated.ReadStrings("SELECT repository_id || ':' || coalesce(prefix, '-') || ':' || number FROM tasks ORDER BY number;")
            .Should().Equal($"{Removed}:WEB:3", $"{WithPrefix}:WEB:12");
        migrated.ReadInt64("SELECT count(*) FROM pragma_table_info('repositories') WHERE name IN ('task_prefix', 'next_task_number');").Should().Be(0);
    }

    private MigrationRunner Runner(MigrationScripts scripts) =>
        new(Database.Connections(_root), scripts, _time, new RecordingLogger<MigrationRunner>());
}
