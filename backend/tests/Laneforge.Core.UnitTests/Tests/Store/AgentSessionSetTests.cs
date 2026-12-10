namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class AgentSessionSetTests : StoreTestingBase
{
    [Fact]
    public async Task AddAsync_Should_RoundTripAllFields_When_ValuesAreSet()
    {
        var repository = await AddRepositoryAsync();
        var lane = await AddLaneAsync(repository.Id, "feature");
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
            StoreFactory.At(1),
            StoreFactory.At(2),
            conciseResponses: true,
            compactCommandOutput: true);

        await SaveAsync(database => database.AgentSessions.Add(session));

        (await FindAsync(session.Id)).Should().Be(session);
    }

    [Fact]
    public async Task AddAsync_Should_RoundTripNulls_When_OptionalValuesAreMissing()
    {
        var session = StoreFactory.NewSession();

        await SaveAsync(database => database.AgentSessions.Add(session));

        (await FindAsync(session.Id)).Should().Be(session);
    }

    [Fact]
    public async Task FindByExternalIdAsync_Should_MatchVendorAndId_When_SessionExists()
    {
        var session = await AddSessionAsync(externalSessionId: "external-1");

        using var database = CreateDatabase();
        var found = await database.AgentSessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, "external-1", CurrentCancellationToken);
        var otherVendor = await database.AgentSessions.FindByExternalIdAsync(AgentVendor.Codex, "external-1", CurrentCancellationToken);
        var otherId = await database.AgentSessions.FindByExternalIdAsync(AgentVendor.ClaudeCode, "external-2", CurrentCancellationToken);

        found.Should().Be(session);
        otherVendor.Should().BeNull();
        otherId.Should().BeNull();
    }

    [Fact]
    public async Task Update_Should_WriteEveryField_When_SessionExists()
    {
        var session = await AddSessionAsync();
        var changed = session with
        {
            ExternalSessionId = "external-1",
            Status = AgentSessionStatus.Idle,
            Title = "Renamed",
            TotalCostUsd = 0.5,
            CreatedAt = StoreFactory.At(99),
            UpdatedAt = StoreFactory.At(10)
        };

        await SaveAsync(database => database.AgentSessions.Update(changed));

        (await FindAsync(session.Id)).Should().Be(changed);
    }

    [Fact]
    public async Task AddAsync_Should_RoundTripEveryStatus_When_StatusIsSet()
    {
        var sessions = Enum.GetValues<AgentSessionStatus>()
            .Select(status => StoreFactory.NewSession() with { Status = status })
            .ToList();

        await SaveAsync(database => sessions.ForEach(database.AgentSessions.Add));

        foreach (var session in sessions)
        {
            (await FindAsync(session.Id))!.Status.Should().Be(session.Status);
        }
    }

    [Fact]
    public async Task Update_Should_ChangeNothing_When_SessionDoesNotExist()
    {
        var missing = StoreFactory.NewSession();

        await SaveAsync(database => database.AgentSessions.Update(missing));

        (await FindAsync(missing.Id)).Should().BeNull();
    }

    [Fact]
    public async Task ListAsync_Should_OrderByUpdatedAtDescending_When_SeveralSessionsExist()
    {
        var older = await AddSessionAsync(minutes: 1);
        var newer = await AddSessionAsync(minutes: 5);

        using var database = CreateDatabase();
        var sessions = await database.AgentSessions.NewestFirst().ToListAsync(CurrentCancellationToken);

        sessions.Select(session => session.Id).Should().Equal(newer.Id, older.Id);
    }

    [Fact]
    public async Task RemoveAsync_Should_SetSessionReferencesToNull_When_LaneOrRepositoryIsDeleted()
    {
        var repository = await AddRepositoryAsync();
        var lane = await AddLaneAsync(repository.Id, "feature");
        var session = await AddSessionAsync(repository.Id, lane.Id);

        await SaveAsync(database => database.Lanes.Remove(lane));
        var afterLane = await FindAsync(session.Id);
        await SaveAsync(database => database.Repositories.Remove(repository));
        var afterRepository = await FindAsync(session.Id);

        afterLane.Should().Be(session with { LaneId = null });
        afterRepository.Should().Be(session with { LaneId = null, RepositoryId = null });
    }

    [Fact]
    public async Task Update_Should_StoreRevision_When_RevisionIsSet()
    {
        var session = await AddSessionAsync();

        await SaveAsync(database => database.AgentSessions.Update(session with { Revision = 7 }));

        (await FindAsync(session.Id))!.Revision.Should().Be(7);
    }

    [Fact]
    public async Task Update_Should_StoreArchiveAndVerification_When_ValuesAreSet()
    {
        var session = await AddSessionAsync();

        await SaveAsync(database => database.AgentSessions.Update(session with
        {
            ArchivedAt = StoreFactory.At(3),
            LastVerificationCommand = "pnpm test",
            LastVerificationPassed = true,
            LastVerificationAt = StoreFactory.At(4)
        }));
        var stored = await FindAsync(session.Id);
        await SaveAsync(database => database.AgentSessions.Update(stored! with { ArchivedAt = null }));
        var restored = await FindAsync(session.Id);

        stored!.ArchivedAt.Should().Be(StoreFactory.At(3));
        stored.LastVerificationCommand.Should().Be("pnpm test");
        stored.LastVerificationPassed.Should().BeTrue();
        stored.LastVerificationAt.Should().Be(StoreFactory.At(4));
        restored!.ArchivedAt.Should().BeNull();
        restored.LastVerificationCommand.Should().Be("pnpm test");
    }

    private async Task<AgentSession?> FindAsync(Guid sessionId)
    {
        using var database = CreateDatabase();
        return await database.AgentSessions.FindAsync(sessionId, CurrentCancellationToken);
    }
}
