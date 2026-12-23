using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Costs.Pricing;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Costs;

public sealed class CostRecordFactoryTests
{
    private readonly FakeTimeProvider _time = new(Now);
    private readonly CostRecordFactory _factory;
    private readonly AgentSessionRecord _session = new()
    {
        Id = Guid.NewGuid(),
        RepositoryId = Guid.NewGuid(),
        LaneId = Guid.NewGuid(),
        AgentId = new AgentId("codex"),
        Cwd = "/repo"
    };

    public CostRecordFactoryTests()
    {
        _factory = new CostRecordFactory(_time);
    }

    [Fact]
    public void Reported_cost_becomes_a_reported_record_with_session_ids()
    {
        var at = Now.AddMinutes(-3);
        var record = _factory.Create(_session, 7, new UsageReported(AUsage(at: at), new AgentCost(0.2, null, AgentCostSource.Reported)));

        record.Should().NotBeNull();
        record!.CostUsd.Should().Be(0.2);
        record.CostSource.Should().Be(CostSourceContract.Reported);
        record.SessionId.Should().Be(_session.Id);
        record.RepositoryId.Should().Be(_session.RepositoryId);
        record.LaneId.Should().Be(_session.LaneId);
        record.AgentId.Should().Be(_session.AgentId);
        record.EventSequence.Should().Be(7);
        record.OccurredAt.Should().Be(at);
        record.InputTokens.Should().Be(1000);
    }

    [Fact]
    public void Estimated_source_is_mapped_by_name()
    {
        var record = _factory.Create(_session, 1, new UsageReported(AUsage(), new AgentCost(0.2, null, AgentCostSource.Estimated)));

        record!.CostSource.Should().Be(CostSourceContract.Estimated);
    }

    [Fact]
    public void Unpriced_usage_keeps_its_tokens_without_cost()
    {
        var record = _factory.Create(_session, 1, new UsageReported(AUsage("my-local-model"), new AgentCost(null, null, AgentCostSource.Reported)));

        record!.CostUsd.Should().BeNull();
        record.CostSource.Should().BeNull();
        record.OccurredAt.Should().Be(Now);
    }

    [Fact]
    public void No_usage_and_no_cost_creates_nothing()
    {
        _factory.Create(_session, 1, new UsageReported(AUsage(input: 0, output: 0), new AgentCost(null, null, AgentCostSource.Reported))).Should().BeNull();
    }
}
