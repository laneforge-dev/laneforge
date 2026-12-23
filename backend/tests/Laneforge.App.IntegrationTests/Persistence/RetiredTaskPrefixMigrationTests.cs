using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence.Migrations;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class RetiredTaskPrefixMigrationTests : IDisposable
{
    private const string Active = "11111111-1111-1111-1111-111111111111";
    private const string Removed = "22222222-2222-2222-2222-222222222222";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "retired-task-prefix-migration", Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _time = new(Seed.Now);

    public void Dispose() => TestDirectory.Delete(_root);

    [Fact]
    public async Task Prefixes_of_removed_repositories_are_retired_after_their_highest_number()
    {
        var scripts = new MigrationScripts();
        var earlier = scripts.All.TakeWhile(static script => !script.File.EndsWith("_RetiredTaskPrefixes.sql", StringComparison.Ordinal));
        await Runner(new MigrationScripts([.. earlier])).RunAsync(TestContext.Current.CancellationToken);
        using (var connection = Database.Open(_root))
        {
            connection.Execute($"""
                INSERT INTO repositories (id, path, name, base_branch, registered_at, deleted_at) VALUES
                    ('{Active}', '/web', 'web', 'main', '2026-01-01T00:00:00.0000000+00:00', NULL),
                    ('{Removed}', '/old', 'old', 'main', '2026-01-01T00:00:00.0000000+00:00', '2026-01-02T00:00:00.0000000+00:00');
                INSERT INTO repository_task_prefixes (id, repository_id, prefix, position, is_default, next_number) VALUES
                    ('{Active}', '{Active}', 'WEB', 0, 1, 13);
                INSERT INTO tasks (id, repository_id, prefix, number, title, description, status, priority, rank, revision, created_at, updated_at, status_changed_at) VALUES
                    ('aaaaaaaa-0000-0000-0000-000000000001', '{Active}', 'WEB', 12, 'Web', '', 'backlog', 'none', 'a', 1, '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00'),
                    ('aaaaaaaa-0000-0000-0000-000000000002', '{Removed}', 'OPS', 3, 'Old', '', 'backlog', 'none', 'b', 1, '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00'),
                    ('aaaaaaaa-0000-0000-0000-000000000003', '{Removed}', 'OPS', 7, 'Older', '', 'backlog', 'none', 'c', 1, '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00'),
                    ('aaaaaaaa-0000-0000-0000-000000000004', '{Removed}', NULL, 9, 'Bare', '', 'backlog', 'none', 'd', 1, '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00', '2026-01-01T00:00:00.0000000+00:00');
                """);
        }

        await Runner(scripts).RunAsync(TestContext.Current.CancellationToken);

        using var migrated = Database.Open(_root);
        migrated.ReadStrings("SELECT prefix || ':' || next_number FROM retired_task_prefixes;").Should().Equal("OPS:8");
        migrated.ReadStrings("SELECT prefix || ':' || next_number FROM repository_task_prefixes;").Should().Equal("WEB:13");
    }

    private MigrationRunner Runner(MigrationScripts scripts) =>
        new(Database.Connections(_root), scripts, _time, new RecordingLogger<MigrationRunner>());
}
