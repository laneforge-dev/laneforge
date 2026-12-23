using Laneforge.Agents.Models.Events;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Sessions;

public sealed class SessionStateReducerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Usage_without_a_known_cost_leaves_the_total_unknown()
    {
        var session = new AgentSessionRecord();

        SessionStateReducer.Apply(session, new UsageReported(AUsage("my-local-model"), new AgentCost(null, null, AgentCostSource.Reported)), 1, Now);

        session.TotalCostUsd.Should().BeNull();
        session.CostEstimated.Should().BeFalse();
    }

    [Fact]
    public void Usage_without_a_known_cost_keeps_the_total_so_far()
    {
        var session = new AgentSessionRecord();
        SessionStateReducer.Apply(session, new UsageReported(AUsage("gpt-5.6-sol"), new AgentCost(0.25, null, AgentCostSource.Estimated)), 1, Now);

        SessionStateReducer.Apply(session, new UsageReported(AUsage("my-local-model"), new AgentCost(null, null, AgentCostSource.Reported)), 2, Now);

        session.TotalCostUsd.Should().Be(0.25);
        session.CostEstimated.Should().BeTrue();
    }

    [Fact]
    public void Estimated_usage_adds_to_the_total_and_marks_it_estimated()
    {
        var session = new AgentSessionRecord();

        SessionStateReducer.Apply(session, new UsageReported(AUsage("gpt-5.6-sol"), new AgentCost(0.25, null, AgentCostSource.Estimated)), 1, Now);
        SessionStateReducer.Apply(session, new UsageReported(AUsage("gpt-5.6-sol"), new AgentCost(0.5, null, AgentCostSource.Estimated)), 2, Now);

        session.TotalCostUsd.Should().Be(0.75);
        session.CostEstimated.Should().BeTrue();
    }

    [Fact]
    public void A_cleared_session_adds_the_cost_of_the_new_agent_session()
    {
        var session = new AgentSessionRecord();

        SessionStateReducer.Apply(session, Reported(0.015, 0.015), 1, Now);
        SessionStateReducer.Apply(session, new SessionCleared(), 2, Now);
        SessionCosts.OfAgentSession(session).Should().BeApproximately(0, 1e-9);
        SessionStateReducer.Apply(session, Reported(0.02, 0.02), 3, Now);
        SessionStateReducer.Apply(session, Reported(0.01, 0.03), 4, Now);

        session.TotalCostUsd.Should().BeApproximately(0.045, 1e-9);
        SessionCosts.OfAgentSession(session).Should().BeApproximately(0.03, 1e-9);
    }

    [Fact]
    public void An_agent_that_starts_counting_again_does_not_lower_the_total()
    {
        var session = new AgentSessionRecord { TotalCostUsd = 0.5 };

        SessionStateReducer.Apply(session, Reported(0.03, 0.03), 1, Now);

        session.TotalCostUsd.Should().BeApproximately(0.53, 1e-9);
        SessionCosts.OfAgentSession(session).Should().BeApproximately(0.03, 1e-9);
    }

    [Fact]
    public void A_failed_turn_without_costs_keeps_the_total()
    {
        var session = new AgentSessionRecord { TotalCostUsd = 0.5 };

        SessionStateReducer.Apply(session, Reported(0, 0), 1, Now);

        session.TotalCostUsd.Should().Be(0.5);
        SessionCosts.OfAgentSession(session).Should().Be(0.5);
    }

    [Fact]
    public void The_first_reported_total_replaces_the_estimate()
    {
        var session = new AgentSessionRecord { TotalCostUsd = 0.6, CostEstimated = true, EarlierCostUsd = 0.1 };

        SessionStateReducer.Apply(session, Reported(0.4, 0.4), 1, Now);

        session.TotalCostUsd.Should().BeApproximately(0.5, 1e-9);
        session.CostEstimated.Should().BeFalse();
    }

    [Theory]
    [InlineData(AgentStatus.Idle)]
    [InlineData(AgentStatus.Stopped)]
    [InlineData(AgentStatus.Failed)]
    public void The_run_purpose_ends_with_the_run(AgentStatus status)
    {
        var session = new AgentSessionRecord { RunPurpose = AgentRunPurposeContract.ResolveConflicts };

        SessionStateReducer.Apply(session, AgentEvents.Status(status), 1, Now);

        session.RunPurpose.Should().BeNull();
    }

    [Fact]
    public void The_run_purpose_stays_while_the_agent_works()
    {
        var session = new AgentSessionRecord { RunPurpose = AgentRunPurposeContract.UpdateFromBase };

        SessionStateReducer.Apply(session, new PromptSent("Merge main", []), 1, Now);
        SessionStateReducer.Apply(session, AgentEvents.Status(AgentStatus.Running), 2, Now);
        SessionStateReducer.Apply(session, AgentEvents.Text("Merging"), 3, Now);

        session.RunPurpose.Should().Be(AgentRunPurposeContract.UpdateFromBase);
    }

    [Fact]
    public void The_run_purpose_ends_when_the_agent_needs_input()
    {
        var session = new AgentSessionRecord { RunPurpose = AgentRunPurposeContract.CheckOverlaps };

        SessionStateReducer.Apply(session, AgentEvents.Approval("request-1", "Bash"), 1, Now);

        session.RunPurpose.Should().BeNull();
    }

    private static UsageReported Reported(double turnUsd, double totalUsd) =>
        new(AUsage("claude-haiku-5-5"), new AgentCost(turnUsd, totalUsd, AgentCostSource.Reported));
}
