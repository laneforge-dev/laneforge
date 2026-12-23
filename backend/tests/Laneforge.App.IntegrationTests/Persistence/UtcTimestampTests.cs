using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class UtcTimestampTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Local = new(2026, 3, 4, 12, 30, 0, TimeSpan.FromHours(2));
    private AppHarness _harness = null!;

    public async ValueTask InitializeAsync()
    {
        _harness = AppHarness.Create().Build();
        await _harness.InitializeAsync();
    }

    public async ValueTask DisposeAsync() => await _harness.DisposeAsync();

    [Fact]
    public async Task Writing_a_non_utc_offset_stores_utc_text()
    {
        var repository = Seed.Repository();
        repository.RegisteredAt = Local;
        repository.DeletedAt = Local;

        await _harness.CommitAsync(work => work.Store.Repositories.Add(repository));

        using var connection = Database.Open(_harness.DataRoot);
        connection.ReadStrings($"SELECT {RepositoryColumns.RegisteredAt} || '|' || {RepositoryColumns.DeletedAt} FROM {RepositoryTable.Name};")
            .Should().Equal("2026-03-04T10:30:00.0000000+00:00|2026-03-04T10:30:00.0000000+00:00");
    }

    [Fact]
    public async Task Reading_a_stored_non_utc_offset_yields_utc()
    {
        var repository = Seed.Repository();
        await _harness.CommitAsync(work => work.Store.Repositories.Add(repository));
        using (var connection = Database.Open(_harness.DataRoot))
        {
            connection.Execute($"UPDATE {RepositoryTable.Name} SET {RepositoryColumns.RegisteredAt} = '2026-03-04T12:30:00.0000000+02:00', {RepositoryColumns.DeletedAt} = '2026-03-04T12:30:00.0000000+02:00';");
        }

        var stored = await _harness.ReadAsync(store => store.Repositories.Single());

        stored.RegisteredAt.Should().Be(Local);
        stored.RegisteredAt.Offset.Should().Be(TimeSpan.Zero);
        stored.DeletedAt.Should().Be(Local);
        stored.DeletedAt!.Value.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task Comparing_with_a_non_utc_offset_matches_the_utc_instant()
    {
        var repository = Seed.Repository();
        repository.RegisteredAt = Local;
        await _harness.CommitAsync(work => work.Store.Repositories.Add(repository));

        var matches = await _harness.ReadAsync(store => store.Repositories.Count(row => row.RegisteredAt == Local));

        matches.Should().Be(1);
    }
}
