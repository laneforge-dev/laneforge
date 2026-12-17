using Laneforge.App.Costs.Insights;
using Laneforge.Contracts.Sessions.Models;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Costs;

public sealed class CostInputsTests
{
    [Fact]
    public void Retry_flag_follows_the_activity_order_by_sequence()
    {
        var session = ACostSession();
        CostActivity[] activity =
        [
            ACostActivity(CostActivityKind.Prompt, 1),
            ACostActivity(CostActivityKind.ToolFinished, 3, "t", isError: true),
            ACostActivity(CostActivityKind.Prompt, 5),
            ACostActivity(CostActivityKind.Retry, 7)
        ];
        var records = new[] { ACostRecord(sequence: 2), ACostRecord(sequence: 4), ACostRecord(sequence: 6), ACostRecord(sequence: 8) };

        var input = CostInputs.Build(session, records, new SessionCostActivity(activity), DateTimeOffset.MinValue, DateTimeOffset.MaxValue);

        input.Usages.Select(usage => usage.Retry).Should().Equal(false, true, false, true);
    }

    [Fact]
    public void Activity_outside_the_range_is_left_out_but_keeps_the_retry_state()
    {
        var session = ACostSession();
        CostActivity[] activity =
        [
            ACostActivity(CostActivityKind.Retry, 1, at: Now.AddDays(-2)),
            ACostActivity(CostActivityKind.FileChanged, 3, filePath: "/a", at: Now)
        ];

        var input = CostInputs.Build(session, [ACostRecord(sequence: 2, at: Now)], new SessionCostActivity(activity), Now.AddDays(-1), Now.AddDays(1));

        input.Activity.Should().ContainSingle().Which.Kind.Should().Be(CostActivityKind.FileChanged);
        input.Usages.Should().ContainSingle().Which.Retry.Should().BeTrue();
    }

    [Fact]
    public void Main_model_costs_and_estimates_are_computed_once()
    {
        var session = ACostSession();
        var records = new[]
        {
            ACostRecord(costUsd: 1, model: "claude-opus-5-5", input: 10, output: 10, sequence: 1),
            ACostRecord(costUsd: 2, model: "claude-sonnet-5-5", input: 1000, output: 10, sequence: 2, source: CostSourceContract.Estimated),
            ACostRecord(costUsd: null, model: "unknown-model", input: 5, sequence: 3)
        };

        var input = CostInputs.Build(session, records, new SessionCostActivity([]), DateTimeOffset.MinValue, DateTimeOffset.MaxValue);

        input.MainModel.Should().Be("claude-sonnet-5-5");
        input.CostUsd.Should().Be(3);
        input.EstimatedUsd.Should().Be(2);
        input.Usages.Select(usage => usage.Estimated).Should().Equal(false, true, false);
    }
}
