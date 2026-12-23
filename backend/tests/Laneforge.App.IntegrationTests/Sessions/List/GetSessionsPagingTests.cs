using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.List;
using Laneforge.App.Sessions.Models;
using Laneforge.Testing.Hosting;
using SQLite.Framework;

namespace Laneforge.App.IntegrationTests.Sessions.List;

public sealed class GetSessionsPagingTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().Build();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private DateTimeOffset Now => _harness.Time.GetUtcNow();

    [Fact]
    public async Task Pages_are_ordered_by_newest_update_and_stable_for_equal_timestamps()
    {
        var sessions = new List<AgentSessionRecord>();
        for (var index = 0; index < 7; index++)
        {
            var updatedAt = Now - TimeSpan.FromMinutes(index / 3);
            sessions.Add(await _harness.AddSessionAsync(session => session.UpdatedAt = updatedAt));
        }

        var expected = sessions
            .OrderByDescending(session => session.UpdatedAt)
            .ThenByDescending(session => session.Id.ToString("D"), StringComparer.Ordinal)
            .Select(session => session.Id)
            .ToList();

        var seen = new List<Guid>();
        string? after = null;
        var pages = 0;
        do
        {
            var page = await _harness.QueryAsync(new GetSessionsQuery(null, false, after, 3));
            seen.AddRange(page.Sessions.Select(session => session.Id));
            after = page.Next;
            pages++;
        }
        while (after is not null);

        seen.Should().Equal(expected);
        pages.Should().Be(3);
    }

    [Fact]
    public async Task Next_is_null_on_the_last_page()
    {
        await _harness.AddSessionAsync();
        await _harness.AddSessionAsync();

        var page = await _harness.QueryAsync(new GetSessionsQuery(null, false, null, 2));

        page.Sessions.Should().HaveCount(2);
        page.Next.Should().BeNull();
    }

    [Fact]
    public async Task Deleted_rows_are_excluded_and_archived_rows_only_on_request()
    {
        var active = await _harness.AddSessionAsync();
        var archived = await _harness.AddSessionAsync(session => session.ArchivedAt = Now);
        await _harness.AddSessionAsync(session => session.DeletedAt = Now);

        var withoutArchived = await _harness.QueryAsync(new GetSessionsQuery(null, false, null, GetSessionsQuery.DefaultTake));
        var withArchived = await _harness.QueryAsync(new GetSessionsQuery(null, true, null, GetSessionsQuery.DefaultTake));

        withoutArchived.Sessions.Select(session => session.Id).Should().Equal(active.Id);
        withArchived.Sessions.Select(session => session.Id).Should().BeEquivalentTo([active.Id, archived.Id]);
    }

    [Fact]
    public async Task The_lane_filter_returns_only_sessions_of_that_lane()
    {
        var first = await _harness.AddSessionAsync();
        await _harness.AddSessionAsync();

        var page = await _harness.QueryAsync(new GetSessionsQuery(first.LaneId, false, null, GetSessionsQuery.DefaultTake));

        page.Sessions.Select(session => session.Id).Should().Equal(first.Id);
    }

    [Fact]
    public void The_first_and_later_pages_use_the_session_list_index()
    {
        const string first = "SELECT id, updated_at FROM agent_sessions WHERE deleted_at IS NULL AND archived_at IS NULL ORDER BY updated_at DESC, id DESC LIMIT 101";
        const string next = "SELECT id, updated_at FROM agent_sessions WHERE deleted_at IS NULL AND archived_at IS NULL AND (updated_at, id) < (@after_updated_at, @after_id) ORDER BY updated_at DESC, id DESC LIMIT 101";

        var firstPlan = _harness.Explain(first);
        var nextPlan = _harness.Explain(
            next,
            new SQLiteParameter { Name = "@after_updated_at", Value = "2026-01-01T00:00:00.0000000+00:00" },
            new SQLiteParameter { Name = "@after_id", Value = Guid.NewGuid().ToString("D") });

        firstPlan.Should().Contain(detail => detail.Contains("ix_agent_sessions_updated_at", StringComparison.Ordinal));
        firstPlan.Should().NotContain(detail => detail.Contains("TEMP B-TREE", StringComparison.Ordinal));
        nextPlan.Should().Contain(detail => detail.Contains("ix_agent_sessions_updated_at", StringComparison.Ordinal));
        nextPlan.Should().NotContain(detail => detail.Contains("TEMP B-TREE", StringComparison.Ordinal));
    }
}
