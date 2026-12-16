using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Insights.Rules;
using Laneforge.App.Costs.Pricing;
using Laneforge.Contracts.Costs.Models;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Costs;

public sealed class CostAnalyzerTests
{
    [Fact]
    public void Keeps_the_top_three_per_kind()
    {
        CostSessionInput[] inputs = [.. Enumerable.Range(0, 5).Select(index => ACostInput(ACostSession(), [ACostRecord(costUsd: index)]))];
        var analyzer = new CostAnalyzer([new EverySessionRule("test")], new ModelPricing());

        var insights = analyzer.FindInsights(inputs, [], new HashSet<CostInsightSettingContract>());

        insights.Should().HaveCount(CostAnalyzer.MaximumPerKind);
        insights.Select(insight => insight.SessionId).Should().Equal(inputs[4].Session.SessionId, inputs[3].Session.SessionId, inputs[2].Session.SessionId);
    }

    [Fact]
    public void Drops_insights_whose_setting_is_enabled()
    {
        CostSessionInput[] inputs = [.. Enumerable.Range(0, 2).Select(index => ACostInput(ACostSession(), [ACostRecord(costUsd: index)]))];
        var analyzer = new CostAnalyzer(
            [new EverySessionRule(VerboseCommandOutputRule.Kind), new EverySessionRule(VerboseResponsesRule.Kind), new EverySessionRule("test")],
            new ModelPricing());

        var insights = analyzer.FindInsights(inputs, [], new HashSet<CostInsightSettingContract> { CostInsightSettingContract.CompactCommandOutput });

        insights.Select(insight => insight.Kind).Distinct().Should().BeEquivalentTo([VerboseResponsesRule.Kind, "test"]);
    }

    private sealed class EverySessionRule(string kind) : ICostInsightRule
    {
        public IEnumerable<CostInsight> Evaluate(CostInsightContext context) =>
            context.Sessions.Select(input => new CostInsight(kind, CostInsightSeverityContract.Low, input.Session.SessionId, "t", "d", new Dictionary<string, string>(), null, true));
    }
}
