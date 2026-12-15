using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Yield;
using Laneforge.Contracts.Costs.Models;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Costs;

public sealed class CostYieldAggregatorTests
{
    [Fact]
    public void Totals_lane_outcomes_per_session_lane()
    {
        var shipped = ACostSession();
        var reverted = ACostSession();
        var unknown = ACostSession();
        CostSessionInput[] inputs =
        [
            ACostInput(shipped, [ACostRecord(costUsd: 4)]),
            ACostInput(reverted, [ACostRecord(costUsd: 1), ACostRecord(costUsd: 0.5)]),
            ACostInput(unknown, [ACostRecord(costUsd: 2)])
        ];
        var yields = new Dictionary<Guid, LaneYieldContract>
        {
            [shipped.LaneId] = LaneYieldContract.Productive,
            [reverted.LaneId] = LaneYieldContract.Reverted
        };

        var summary = CostYieldAggregator.Summarize(inputs, yields);

        summary.Totals[LaneYieldContract.Productive].Should().Be(4);
        summary.Totals[LaneYieldContract.Reverted].Should().Be(1.5);
        summary.Totals[LaneYieldContract.Ambiguous].Should().Be(2);
        summary.Sessions[reverted.SessionId].Should().Be(LaneYieldContract.Reverted);
    }
}
