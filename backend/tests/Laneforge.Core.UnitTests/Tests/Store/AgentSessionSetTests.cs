namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class AgentSessionSetTests
{
    [Fact]
    public async Task AddAsync_Should_RoundTripAllFields_When_ValuesAreSet()
    {
        using var database = StoreTestDatabase.Create();
        var repository = StoreTestDatabase.NewRepository("/repos/app");
        database.Repositories.Add(repository);
        await database.SaveChangesAsync(CancellationToken.None);
        var lane = StoreTestDatabase.NewLane(repository.Id, "feature");
        database.Lanes.Add(lane);
        await database.SaveChangesAsync(CancellationToken.None);
        var session = new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Observed,
            AgentVendor.Codex,
            repository.Id,
            lane.Id,
            "external-1",
            "/repos/app",
            "plan",
            AgentSessionStatus.Running,
            "Fix bug",
            1.25,
            StoreTestDatabase.At(1),
            StoreTestDatabase.At(2),
            conciseResponses: true,
            compactCommandOutput: true);

        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Sessions.FindAsync(session.Id, CancellationToken.None)).Should().Be(session);
    }

    [Fact]
    public async Task AddAsync_Should_RoundTripNulls_When_OptionalValuesAreMissing()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();

        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Sessions.FindAsync(session.Id, CancellationToken.None)).Should().Be(session);
    }

    [Fact]
    public async Task FindByExternalIdAsync_Should_MatchVendorAndId_When_SessionExists()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession(externalSessionId: "external-1");
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);

        var found = await database.Sessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, "external-1", CancellationToken.None);
        var otherVendor = await database.Sessions.FindByExternalIdAsync(AgentVendor.Codex, "external-1", CancellationToken.None);
        var otherId = await database.Sessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, "external-2", CancellationToken.None);

        found.Should().Be(session);
        otherVendor.Should().BeNull();
        otherId.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_Should_ChangeMutableFieldsAndKeepCreatedAt_When_SessionExists()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);
        var changed = session with
        {
            ExternalSessionId = "external-1",
            Status = AgentSessionStatus.Idle,
            Title = "Renamed",
            TotalCostUsd = 0.5,
            CreatedAt = StoreTestDatabase.At(99),
            UpdatedAt = StoreTestDatabase.At(10)
        };

        database.Sessions.Update(changed);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Sessions.FindAsync(session.Id, CancellationToken.None))
            .Should().Be(changed with { CreatedAt = session.CreatedAt });
    }

    [Fact]
    public async Task Update_Should_ChangeNothing_When_SessionDoesNotExist()
    {
        using var database = StoreTestDatabase.Create();
        var missing = StoreTestDatabase.NewSession();

        database.Sessions.Update(missing);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Sessions.FindAsync(missing.Id, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task ListAsync_Should_OrderByUpdatedAtDescending_When_SeveralSessionsExist()
    {
        using var database = StoreTestDatabase.Create();
        var older = StoreTestDatabase.NewSession(minutes: 1);
        var newer = StoreTestDatabase.NewSession(minutes: 5);
        database.Sessions.Add(older);
        await database.SaveChangesAsync(CancellationToken.None);
        database.Sessions.Add(newer);
        await database.SaveChangesAsync(CancellationToken.None);

        var sessions = await database.Sessions.NewestFirst().ToListAsync(CancellationToken.None);

        sessions.Select(session => session.Id).Should().Equal(newer.Id, older.Id);
    }

    [Fact]
    public async Task RemoveAsync_Should_SetSessionReferencesToNull_When_LaneOrRepositoryIsDeleted()
    {
        using var database = StoreTestDatabase.Create();
        var repository = StoreTestDatabase.NewRepository("/repos/app");
        database.Repositories.Add(repository);
        await database.SaveChangesAsync(CancellationToken.None);
        var lane = StoreTestDatabase.NewLane(repository.Id, "feature");
        database.Lanes.Add(lane);
        await database.SaveChangesAsync(CancellationToken.None);
        var session = StoreTestDatabase.NewSession(repository.Id, lane.Id);
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Lanes.Remove(lane);
        await database.SaveChangesAsync(CancellationToken.None);
        var afterLane = await database.Sessions.FindAsync(session.Id, CancellationToken.None);
        database.Repositories.Remove(repository);
        await database.SaveChangesAsync(CancellationToken.None);
        var afterRepository = await database.Sessions.FindAsync(session.Id, CancellationToken.None);

        afterLane.Should().Be(session with { LaneId = null });
        afterRepository.Should().Be(session with { LaneId = null, RepositoryId = null });
    }

    [Fact]
    public async Task SetArchivedAt_Should_StoreAndClearArchive_When_SessionExists()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Sessions.SetArchivedAt(session.Id, StoreTestDatabase.At(5));
        await database.SaveChangesAsync(CancellationToken.None);
        var archived = await database.Sessions.FindAsync(session.Id, CancellationToken.None);
        database.Sessions.SetArchivedAt(session.Id, null);
        await database.SaveChangesAsync(CancellationToken.None);
        var restored = await database.Sessions.FindAsync(session.Id, CancellationToken.None);

        archived!.ArchivedAt.Should().Be(StoreTestDatabase.At(5));
        restored!.ArchivedAt.Should().BeNull();
        restored.UpdatedAt.Should().Be(session.UpdatedAt);
    }

    [Fact]
    public async Task SetArchivedAt_Should_IncrementRevision_When_ArchiveChanges()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Sessions.SetArchivedAt(session.Id, StoreTestDatabase.At(5));
        await database.SaveChangesAsync(CancellationToken.None);
        database.Sessions.SetArchivedAt(session.Id, null);
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Sessions.FindAsync(session.Id, CancellationToken.None))!.Revision.Should().Be(2);
    }

    [Fact]
    public async Task Update_Should_StoreRevision_When_RevisionIsSet()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Sessions.Update(session with { Revision = 7 });
        await database.SaveChangesAsync(CancellationToken.None);

        (await database.Sessions.FindAsync(session.Id, CancellationToken.None))!.Revision.Should().Be(7);
    }

    [Fact]
    public async Task SetLastVerification_Should_StoreCommandResultAndTime_When_SessionExists()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);

        database.Sessions.SetLastVerification(session.Id, "dotnet test", false, StoreTestDatabase.At(7));
        await database.SaveChangesAsync(CancellationToken.None);

        var stored = await database.Sessions.FindAsync(session.Id, CancellationToken.None);
        stored!.LastVerificationCommand.Should().Be("dotnet test");
        stored.LastVerificationPassed.Should().BeFalse();
        stored.LastVerificationAt.Should().Be(StoreTestDatabase.At(7));
    }

    [Fact]
    public async Task Update_Should_KeepArchiveAndVerification_When_OtherFieldsChange()
    {
        using var database = StoreTestDatabase.Create();
        var session = StoreTestDatabase.NewSession();
        database.Sessions.Add(session);
        await database.SaveChangesAsync(CancellationToken.None);
        database.Sessions.SetArchivedAt(session.Id, StoreTestDatabase.At(3));
        database.Sessions.SetLastVerification(session.Id, "pnpm test", true, StoreTestDatabase.At(4));
        await database.SaveChangesAsync(CancellationToken.None);

        database.Sessions.Update(session with { Title = "Renamed" });
        await database.SaveChangesAsync(CancellationToken.None);

        var stored = await database.Sessions.FindAsync(session.Id, CancellationToken.None);
        stored!.Title.Should().Be("Renamed");
        stored.ArchivedAt.Should().Be(StoreTestDatabase.At(3));
        stored.LastVerificationCommand.Should().Be("pnpm test");
    }
}
