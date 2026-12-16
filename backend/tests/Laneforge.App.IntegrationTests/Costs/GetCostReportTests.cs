using Laneforge.Agents.Models.Identity;
using Laneforge.App.Costs.Models;
using Laneforge.App.Costs.Report;
using Laneforge.App.IntegrationTests.Costs.Support;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class GetCostReportTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = Seed.Now;

    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly FakeAgent _other = FakeAgent.Shared();
    private readonly AppHarness _harness;
    private RepositoryRecord _repository = null!;
    private LaneRecord _lane = null!;

    public GetCostReportTests()
    {
        _harness = AppHarness.Create().WithFakeAgent(_agent).WithFakeAgent(_other).Build();
    }

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        _repository = Seed.Repository("/repo");
        _lane = Seed.Lane(_repository.Id);
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(_repository);
            work.Store.Lanes.Add(_lane);
        });
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task Days_use_the_local_offset()
    {
        var session = await AddSessionAsync(_repository, _lane, _agent);
        await AddCostsAsync(session, new CostAt(Now.AddHours(-3), 1), new CostAt(Now.AddHours(-1), 2), new CostAt(Now.AddHours(1), 4));

        var report = await ReportAsync(Now.AddDays(-7), Now.AddDays(1), 120);

        report.Days.Select(day => day.Key).Should().Equal("2025-12-31", "2026-01-01");
        report.Days.Select(day => day.CostUsd).Should().Equal(1, 6);
        report.TotalUsd.Should().Be(7);
        report.Hours.Should().BeEmpty();
    }

    [Fact]
    public async Task One_day_or_less_reports_hours()
    {
        var session = await AddSessionAsync(_repository, _lane, _agent);
        await AddCostsAsync(session, new CostAt(Now.AddHours(-3), 1), new CostAt(Now.AddHours(-1).AddMinutes(10), 2), new CostAt(Now.AddHours(-1).AddMinutes(20), 4));

        var report = await ReportAsync(Now.AddDays(-1), Now, 0);

        report.Hours.Select(hour => hour.Key).Should().Equal("2025-12-31T21", "2025-12-31T23");
        report.Hours.Select(hour => hour.CostUsd).Should().Equal(1, 6);
    }

    [Fact]
    public async Task Repository_and_agent_filters_narrow_the_report()
    {
        var otherRepository = Seed.Repository("/other");
        var otherLane = Seed.Lane(otherRepository.Id, "other");
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(otherRepository);
            work.Store.Lanes.Add(otherLane);
        });
        var first = await AddSessionAsync(_repository, _lane, _agent);
        var second = await AddSessionAsync(otherRepository, otherLane, _other);
        await AddCostsAsync(first, new CostAt(Now.AddHours(-1), 1));
        await AddCostsAsync(second, new CostAt(Now.AddHours(-1), 2));

        (await ReportAsync(Now.AddDays(-7), Now, 0, repositoryId: otherRepository.Id)).TotalUsd.Should().Be(2);
        (await ReportAsync(Now.AddDays(-7), Now, 0, agent: _agent.Descriptor.Id.Value)).TotalUsd.Should().Be(1);
        var all = await ReportAsync(Now.AddDays(-7), Now, 0);
        all.Repositories.Select(bucket => bucket.Label).Should().Equal("other", "repo");
        all.Agents.Should().HaveCount(2);
    }

    [Fact]
    public async Task Previous_period_totals_cover_the_same_length_before()
    {
        var session = await AddSessionAsync(_repository, _lane, _agent);
        await AddCostsAsync(session, new CostAt(Now.AddDays(-10), 3), new CostAt(Now.AddDays(-2), 1));

        var report = await ReportAsync(Now.AddDays(-7), Now, 0);

        report.TotalUsd.Should().Be(1);
        report.Previous.TotalUsd.Should().Be(3);
        report.Previous.To.Should().Be(report.From);
        report.Previous.From.Should().Be(report.From.AddDays(-7));
    }

    [Fact]
    public async Task Unpriced_tokens_and_models_are_listed()
    {
        var session = await AddSessionAsync(_repository, _lane, _agent);
        await _harness.CommitAsync(work =>
        {
            var record = Cost(session, 1, Now.AddHours(-1), null);
            record.Model = "my-local-model";
            record.InputTokens = 500;
            record.OutputTokens = 50;
            work.Store.CostRecords.Add(record);
        });

        var report = await ReportAsync(Now.AddDays(-7), Now, 0);

        report.UnpricedTokens.Should().Be(550);
        report.UnpricedModels.Should().Equal("my-local-model");
    }

    [Fact]
    public async Task Deleted_sessions_lanes_and_removed_repositories_still_count()
    {
        var removed = Seed.Repository("/gone");
        removed.DeletedAt = Now;
        var deletedLane = Seed.Lane(removed.Id, "old", LaneStatus.Deleted);
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(removed);
            work.Store.Lanes.Add(deletedLane);
        });
        var session = await AddSessionAsync(removed, deletedLane, _agent, deletedAt: Now);
        await AddCostsAsync(session, new CostAt(Now.AddHours(-1), 5));

        var report = await ReportAsync(Now.AddDays(-7), Now, 0);

        report.TotalUsd.Should().Be(5);
        report.Repositories.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Label = "gone", Removed = true });
        report.Lanes.Should().ContainSingle().Which.Label.Should().Be("old");
        report.Sessions.Should().ContainSingle().Which.Deleted.Should().BeTrue();
    }

    [Fact]
    public async Task Reading_the_report_writes_nothing()
    {
        var session = await AddSessionAsync(_repository, _lane, _agent);
        await AddCostsAsync(session, new CostAt(Now.AddHours(-1), 1));
        var before = await _harness.LoadAsync((store, token) => store.Lanes.ToListAsync(token));

        await ReportAsync(Now.AddDays(-7), Now, 0);

        var after = await _harness.LoadAsync((store, token) => store.Lanes.ToListAsync(token));
        after.Should().BeEquivalentTo(before);
        _harness.OpenOperations().Should().BeEmpty();
    }

    private Task<CostSummaryContract> ReportAsync(DateTimeOffset from, DateTimeOffset to, int offset, Guid? repositoryId = null, string? agent = null) =>
        _harness.QueryAsync(new GetCostReportQuery(from, to, offset, repositoryId, agent));

    private async Task<AgentSessionRecord> AddSessionAsync(RepositoryRecord repository, LaneRecord lane, FakeAgent agent, DateTimeOffset? deletedAt = null)
    {
        var session = Seed.Session(repository.Id, lane.Id);
        session.AgentId = agent.Descriptor.Id;
        session.Title = "Task";
        session.Status = AgentSessionStatusContract.Stopped;
        session.DeletedAt = deletedAt;
        await _harness.CommitAsync(work => work.Store.AgentSessions.Add(session));
        return session;
    }

    private async Task AddCostsAsync(AgentSessionRecord session, params CostAt[] costs)
    {
        await _harness.CommitAsync(work =>
        {
            for (var index = 0; index < costs.Length; index++)
            {
                work.Store.CostRecords.Add(Cost(session, index + 1, costs[index].At, costs[index].Cost));
            }
        });
    }

    private static CostRecord Cost(AgentSessionRecord session, long sequence, DateTimeOffset at, double? cost)
    {
        var record = Seed.Cost(session, sequence);
        record.OccurredAt = at;
        record.CostUsd = cost;
        record.Source = cost is null ? null : CostSourceContract.Reported;
        record.Model = "claude-sonnet-4-6";
        record.InputTokens = 100;
        record.OutputTokens = 10;
        return record;
    }
}
