using Laneforge.App.Costs.LaneTokens;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Costs.Responses;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class GetLaneTokensTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = Seed.Now;
    private static readonly DateTimeOffset WindowStart = Now.AddHours(-5);

    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly FakeAgent _other = FakeAgent.Shared();
    private readonly AppHarness _harness;
    private RepositoryRecord _repository = null!;
    private LaneRecord _lane = null!;
    private long _sequence;

    public GetLaneTokensTests()
    {
        _harness = AppHarness.Create().WithFakeAgent(_agent).WithFakeAgent(_other).Build();
    }

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        _repository = Seed.Repository("/repo");
        _lane = Seed.Lane(_repository.Id, "feature");
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(_repository);
            work.Store.Lanes.Add(_lane);
        });
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task Tokens_are_summed_per_lane_and_sorted_by_tokens()
    {
        var second = Seed.Lane(_repository.Id, "fix");
        await _harness.CommitAsync(work => work.Store.Lanes.Add(second));
        var first = await AddSessionAsync(_lane, _agent);
        var other = await AddSessionAsync(_lane, _agent);
        var small = await AddSessionAsync(second, _agent);
        await AddTokensAsync(first, Now.AddHours(-2), 100, 10);
        await AddTokensAsync(other, Now.AddHours(-1), 300, 30);
        await AddTokensAsync(small, Now.AddHours(-1), 50, 5);

        var result = await QueryAsync(WindowStart, Now, _agent.Descriptor.Id.Value);

        result.TotalTokens.Should().Be(495);
        result.Lanes.Select(lane => (lane.LaneName, lane.Tokens)).Should().Equal(("feature", 440L), ("fix", 55L));
        result.Lanes[0].Should().BeEquivalentTo(new
        {
            LaneId = _lane.Id,
            RepositoryId = _repository.Id,
            RepositoryName = "repo",
            Branch = "feature",
            Kind = LaneKind.Branch,
            Removed = false
        });
    }

    [Fact]
    public async Task The_window_includes_its_start_and_excludes_its_end()
    {
        var session = await AddSessionAsync(_lane, _agent);
        await AddTokensAsync(session, WindowStart.AddTicks(-1), 1, 0);
        await AddTokensAsync(session, WindowStart, 10, 0);
        await AddTokensAsync(session, Now.AddTicks(-1), 100, 0);
        await AddTokensAsync(session, Now, 1000, 0);

        var result = await QueryAsync(WindowStart, Now, null);

        result.TotalTokens.Should().Be(110);
        result.From.Should().Be(WindowStart);
        result.To.Should().Be(Now);
    }

    [Fact]
    public async Task The_agent_filter_counts_only_that_agent()
    {
        var mine = await AddSessionAsync(_lane, _agent);
        var theirs = await AddSessionAsync(_lane, _other);
        await AddTokensAsync(mine, Now.AddHours(-1), 100, 0);
        await AddTokensAsync(theirs, Now.AddHours(-1), 7, 0);

        (await QueryAsync(WindowStart, Now, _agent.Descriptor.Id.Value)).TotalTokens.Should().Be(100);
        (await QueryAsync(WindowStart, Now, _other.Descriptor.Id.Value)).TotalTokens.Should().Be(7);
        (await QueryAsync(WindowStart, Now, null)).Lanes.Select(lane => (lane.AgentId, lane.Tokens))
            .Should().Equal((_agent.Descriptor.Id.Value, 100L), (_other.Descriptor.Id.Value, 7L));
    }

    [Fact]
    public async Task The_repository_filter_counts_only_lanes_of_that_repository()
    {
        var elsewhere = Seed.Repository("/elsewhere");
        var foreign = Seed.Lane(elsewhere.Id, "foreign");
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(elsewhere);
            work.Store.Lanes.Add(foreign);
        });
        await AddTokensAsync(await AddSessionAsync(_lane, _agent), Now.AddHours(-1), 100, 0);
        await AddTokensAsync(await AddSessionAsync(foreign, _agent), Now.AddHours(-1), 9, 0);

        var result = await _harness.QueryAsync(new GetLaneTokensQuery(WindowStart, Now, null, _repository.Id));

        result.TotalTokens.Should().Be(100);
        result.Lanes.Should().ContainSingle().Which.LaneId.Should().Be(_lane.Id);
    }

    [Fact]
    public async Task Cost_is_summed_per_lane_and_agent_and_marks_estimates()
    {
        var session = await AddSessionAsync(_lane, _agent);
        await AddTokensAsync(session, Now.AddHours(-2), 100, 0, 0.25, CostSourceContract.Reported);
        await AddTokensAsync(session, Now.AddHours(-1), 50, 0, 0.125, CostSourceContract.Estimated);
        await AddTokensAsync(session, Now.AddHours(-6), 1000, 0, 5, CostSourceContract.Reported);

        var lane = (await QueryAsync(WindowStart, Now, null)).Lanes.Should().ContainSingle().Subject;

        lane.CostUsd.Should().BeApproximately(0.375, 1e-9);
        lane.CostEstimated.Should().BeTrue();
        lane.AgentId.Should().Be(_agent.Descriptor.Id.Value);
    }

    [Fact]
    public async Task Cost_is_unknown_when_no_record_has_a_cost()
    {
        await AddTokensAsync(await AddSessionAsync(_lane, _agent), Now.AddHours(-1), 100, 0);

        var lane = (await QueryAsync(WindowStart, Now, null)).Lanes.Should().ContainSingle().Subject;

        lane.CostUsd.Should().BeNull();
        lane.CostEstimated.Should().BeFalse();
    }

    [Fact]
    public async Task Deleted_lanes_and_removed_repositories_still_count_and_are_marked()
    {
        var removed = Seed.Repository("/gone");
        removed.DeletedAt = Now;
        var deletedLane = Seed.Lane(removed.Id, "old", LaneStatus.Deleted);
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(removed);
            work.Store.Lanes.Add(deletedLane);
        });
        var session = await AddSessionAsync(deletedLane, _agent);
        await AddTokensAsync(session, Now.AddHours(-1), 20, 0);

        var result = await QueryAsync(WindowStart, Now, null);

        result.Lanes.Should().ContainSingle().Which.Should().BeEquivalentTo(new { LaneName = "old", RepositoryName = "gone", Removed = true, Tokens = 20L });
    }

    [Fact]
    public async Task An_empty_window_has_no_lanes()
    {
        var session = await AddSessionAsync(_lane, _agent);
        await AddTokensAsync(session, Now.AddHours(-6), 100, 0);

        var result = await QueryAsync(WindowStart, Now, null);

        result.TotalTokens.Should().Be(0);
        result.Lanes.Should().BeEmpty();
    }

    [Fact]
    public async Task A_missing_end_uses_the_current_time()
    {
        var result = await QueryAsync(WindowStart, null, null);

        result.To.Should().Be(_harness.Time.GetUtcNow());
    }

    private Task<GetLaneTokensResponse> QueryAsync(DateTimeOffset from, DateTimeOffset? to, string? agent) =>
        _harness.QueryAsync(new GetLaneTokensQuery(from, to, agent));

    private async Task<AgentSessionRecord> AddSessionAsync(LaneRecord lane, FakeAgent agent)
    {
        var session = Seed.Session(lane.RepositoryId, lane.Id);
        session.AgentId = agent.Descriptor.Id;
        await _harness.CommitAsync(work => work.Store.AgentSessions.Add(session));
        return session;
    }

    private async Task AddTokensAsync(AgentSessionRecord session, DateTimeOffset at, long input, long output, double? cost = null, CostSourceContract? source = null)
    {
        var record = Seed.Cost(session, ++_sequence);
        record.OccurredAt = at;
        record.InputTokens = input;
        record.OutputTokens = output;
        record.CostUsd = cost;
        record.CostSource = source;
        await _harness.CommitAsync(work => work.Store.CostRecords.Add(record));
    }
}
