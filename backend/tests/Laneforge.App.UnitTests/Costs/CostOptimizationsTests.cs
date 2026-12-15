using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Pricing;
using Laneforge.App.Costs.Report;
using Laneforge.Contracts.Sessions.Models;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Costs;

public sealed class CostOptimizationsTests
{
    [Fact]
    public void Compares_managed_usage_for_the_same_model()
    {
        CostSessionInput[] inputs =
        [
            ACostInput(ACostSession(kind: AgentSessionKindContract.Managed), [ACostRecord(output: 300), ACostRecord(output: 100)]),
            ACostInput(ACostSession(kind: AgentSessionKindContract.Managed, concise: true), [ACostRecord(output: 80)]),
            ACostInput(ACostSession(kind: AgentSessionKindContract.Managed, concise: true, compact: true), [ACostRecord(output: 60)]),
            ACostInput(ACostSession(concise: true), [ACostRecord(output: 1)])
        ];

        var comparison = CostOptimizations.Compare(inputs, new ModelPricing()).Should().ContainSingle().Subject;

        comparison.AgentId.Value.Should().Be(DefaultAgent);
        comparison.Model.Should().Be(DefaultModel);
        comparison.StandardSamples.Should().Be(2);
        comparison.StandardOutputTokens.Should().Be(200);
        comparison.ConciseSamples.Should().Be(2);
        comparison.ConciseOutputTokens.Should().Be(70);
        comparison.OptimizedSamples.Should().Be(1);
        comparison.OptimizedOutputTokens.Should().Be(60);
    }

    [Fact]
    public void Without_concise_samples_there_is_no_comparison()
    {
        CostSessionInput[] inputs = [ACostInput(ACostSession(kind: AgentSessionKindContract.Managed), [ACostRecord()])];

        CostOptimizations.Compare(inputs, new ModelPricing()).Should().BeEmpty();
    }

    [Fact]
    public void Retry_cost_sums_usage_after_a_failed_tool_or_retry()
    {
        var session = ACostSession();
        CostActivity[] activity =
        [
            ACostActivity(CostActivityKind.ToolFinished, 1, "t", isError: true),
            ACostActivity(CostActivityKind.Prompt, 3),
            ACostActivity(CostActivityKind.Retry, 5)
        ];
        var input = CostInputs.Build(session, [ACostRecord(costUsd: 1, sequence: 2), ACostRecord(costUsd: 2, sequence: 4), ACostRecord(costUsd: 4, sequence: 6)], new SessionCostActivity(activity), DateTimeOffset.MinValue, DateTimeOffset.MaxValue);

        CostOptimizations.RetryCostUsd([input]).Should().Be(5);
    }

    [Fact]
    public void One_shot_rate_counts_files_edited_once_per_turn()
    {
        CostActivity[] activity =
        [
            ACostActivity(CostActivityKind.Prompt, 1),
            ACostActivity(CostActivityKind.FileChanged, 2, filePath: "/a"),
            ACostActivity(CostActivityKind.FileChanged, 3, filePath: "/b"),
            ACostActivity(CostActivityKind.FileChanged, 4, filePath: "/b"),
            ACostActivity(CostActivityKind.Prompt, 5),
            ACostActivity(CostActivityKind.FileChanged, 6, filePath: "/a")
        ];

        CostOptimizations.OneShotEditRate([ACostInput(ACostSession(), [], activity)]).Should().BeApproximately(2 / 3d, 1e-9);
        CostOptimizations.OneShotEditRate([ACostInput(ACostSession(), [])]).Should().BeNull();
    }
}
