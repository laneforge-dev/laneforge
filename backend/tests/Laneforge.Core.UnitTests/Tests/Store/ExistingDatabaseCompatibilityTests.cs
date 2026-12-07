using Laneforge.Core.Store.Sqlite;
using SQLite.Framework;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class ExistingDatabaseCompatibilityTests
{
    private const string Fixture = "laneforge-v8.db";

    private static readonly Guid RepositoryAlpha = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RepositoryBeta = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid LaneFeature = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid LaneBare = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid ManagedSession = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid ObservedSession = Guid.Parse("66666666-6666-6666-6666-666666666666");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DateTimeOffset At(int hour, int minute) => new(2026, 11, 22, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public async Task Installation_Should_ReadStoredInstanceId_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var installation = await database.Installation.FirstOrDefaultAsync(Token);

        installation.Should().Be(new Installation(Guid.Parse("a5489ccb-c52f-4651-9a57-8d55ac34d635")));
    }

    [Fact]
    public async Task Repositories_Should_ReadStoredRows_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var repositories = await database.Repositories.OrderByName().ToListAsync(Token);
        var byPath = await database.Repositories.FindByPathAsync(@"C:\Repos\beta", Token);

        repositories.Should().Equal(
            new StoredRepository(RepositoryAlpha, "/repos/Alpha", "Alpha", "main", At(10, 0)),
            new StoredRepository(RepositoryBeta, @"C:\Repos\beta", "beta", "develop", At(10, 5)));
        byPath!.Id.Should().Be(RepositoryBeta);
    }

    [Fact]
    public async Task Lanes_Should_ReadStoredRows_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var lanes = await database.Lanes.ForRepository(RepositoryAlpha).ToListAsync(Token);

        lanes.Should().Equal(
            new StoredLane(LaneFeature, RepositoryAlpha, "feature-x", "lane/feature-x", "/worktrees/feature-x", At(10, 10), "aaaa", "bbbb"),
            new StoredLane(LaneBare, RepositoryAlpha, "bare", "lane/bare", "/worktrees/bare", At(10, 11)));
    }

    [Fact]
    public async Task Sessions_Should_ReadStoredRows_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var sessions = await database.Sessions.NewestFirst().ToListAsync(Token);
        var byExternalId = await database.Sessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, "ext-1", Token);

        sessions.Should().Equal(
            new AgentSession(ManagedSession, AgentSessionKind.Managed, AgentVendor.ClaudeCode, RepositoryAlpha, LaneFeature,
                "ext-1", "/worktrees/feature-x", "plan", AgentSessionStatus.Running, "Title", 1.25, At(10, 20), At(10, 30),
                costEstimated: true, conciseResponses: true, compactCommandOutput: false),
            new AgentSession(ObservedSession, AgentSessionKind.Observed, AgentVendor.Codex, null, null,
                null, "/tmp", null, AgentSessionStatus.Stopped, null, null, At(10, 21), At(10, 22)));
        byExternalId!.Id.Should().Be(ManagedSession);
    }

    [Fact]
    public async Task Events_Should_ReadStoredRows_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var events = await database.Events.ForSession(ManagedSession, 0, 10).ToListAsync(Token);
        var byKind = await database.Events.OfKindsSince(["tool"], At(10, 22)).ToListAsync(Token);

        events.Should().Equal(
            new AgentEventRecord(1, ManagedSession, 1, "message", "{\"text\":\"hi\"}", At(10, 21)),
            new AgentEventRecord(2, ManagedSession, 2, "tool", "{}", At(10, 22)));
        byKind.Should().Equal(new AgentEventRecord(2, ManagedSession, 2, "tool", "{}", At(10, 22)));
    }

    [Fact]
    public async Task Events_Should_ContinueSequence_When_AppendingToVersion8Session()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var appended = new AgentEventRecord(0, ManagedSession, 0, "message", "{}", At(11, 0));
        database.Events.Add(appended);
        await database.SaveChangesAsync(Token);

        appended.Should().Be(new AgentEventRecord(3, ManagedSession, 3, "message", "{}", At(11, 0)));
    }

    [Fact]
    public async Task Cursors_Should_ReadStoredRows_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var withHash = await database.Cursors.FindAsync("/logs/a.jsonl", Token);
        var withoutHash = await database.Cursors.FindAsync("/logs/b.jsonl", Token);

        withHash.Should().Be(new ObservedLogCursor("/logs/a.jsonl", ObservedSession, 10, 20, At(10, 40), "hash"));
        withoutHash.Should().Be(new ObservedLogCursor("/logs/b.jsonl", ManagedSession, 0, 0, At(10, 41)));
    }

    [Fact]
    public async Task Settings_Should_ReadStoredRows_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var settings = await database.Settings.GetAllAsync(Token);

        settings.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["agents.defaultMode"] = "plan",
            ["costs.dailyBudget"] = "12.5"
        });
    }

    [Fact]
    public async Task Open_Should_UpgradeToLatestVersion_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        database.Database.Pragmas.UserVersion.Should().Be(LaneforgeSchema.LatestVersion);
        var current = await database.Sessions.FindAsync(ManagedSession, Token);
        database.Sessions.Update(current! with
        {
            ArchivedAt = At(12, 0),
            LastVerificationCommand = "dotnet build",
            LastVerificationPassed = true,
            LastVerificationAt = At(12, 1)
        });
        database.ResolvedPendingInputs.Add(new ResolvedPendingInput(
            Guid.NewGuid(), ManagedSession, "Approval", "Managed", "Answered", "Deny", "Run", null, null, null, false, At(12, 0), At(12, 2)));
        await database.SaveChangesAsync(Token);

        var session = await database.Sessions.FindAsync(ManagedSession, Token);
        session!.ArchivedAt.Should().Be(At(12, 0));
        session.LastVerificationPassed.Should().BeTrue();
        (await database.ResolvedPendingInputs.NewestResolved(5).ToListAsync(Token)).Should().ContainSingle();
    }

    [Fact]
    public async Task Open_Should_AddRevisionColumnWithZero_When_DatabaseWasWrittenByVersion8()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);

        var managed = await database.Sessions.FindAsync(ManagedSession, Token);
        var observed = await database.Sessions.FindAsync(ObservedSession, Token);
        database.Sessions.Update(managed! with { ArchivedAt = At(12, 0), Revision = managed.Revision + 1 });
        await database.SaveChangesAsync(Token);
        var archived = await database.Sessions.FindAsync(ManagedSession, Token);

        managed!.Revision.Should().Be(0);
        observed!.Revision.Should().Be(0);
        archived!.Revision.Should().Be(1);
    }

    [Fact]
    public async Task Open_Should_AddRevisionColumnWithZero_When_DatabaseWasWrittenByVersion9()
    {
        using var database = StoreTestDatabase.CreateFromFixture(Fixture);
        using (var raw = new SQLiteDatabase(new SQLiteOptionsBuilder(database.DatabasePath).Build()))
        {
            raw.Execute("ALTER TABLE agent_sessions ADD COLUMN archived_at TEXT NULL;");
            raw.Execute("ALTER TABLE agent_sessions ADD COLUMN last_verification_command TEXT NULL;");
            raw.Execute("ALTER TABLE agent_sessions ADD COLUMN last_verification_passed INTEGER NULL;");
            raw.Execute("ALTER TABLE agent_sessions ADD COLUMN last_verification_at TEXT NULL;");
            raw.Pragmas.UserVersion = 9;
        }

        var managed = await database.Sessions.FindAsync(ManagedSession, Token);

        database.Database.Pragmas.UserVersion.Should().Be(LaneforgeSchema.LatestVersion);
        managed!.Revision.Should().Be(0);
    }
}
