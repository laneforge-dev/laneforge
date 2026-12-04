using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis;
using Laneforge.Core.CostAnalysis.Insights;
using Laneforge.Core.CostAnalysis.Models;
using Laneforge.Core.Pricing;
using static Laneforge.Core.UnitTests.Tests.CostAnalysis.CostTestData;

namespace Laneforge.Core.UnitTests.Tests.CostAnalysis;

public sealed class CostAnalyzerTests
{
    [Fact]
    public void FindInsights_Should_KeepTopThreePerKind_OrderedBySeverity()
    {
        var sessions = Enumerable.Range(0, 5).Select(_ => Session()).ToArray();
        CostSessionInput[] inputs = [.. sessions.Select((session, index) => new CostSessionInput(session, [Record(session, index)], []))];
        var analyzer = new CostAnalyzer([new EverySessionRule("test")], new ModelPricing());

        var insights = analyzer.FindInsights(inputs, [], new HashSet<CostInsightSetting>());

        insights.Should().HaveCount(CostAnalyzer.MaximumPerKind);
        insights.Select(insight => insight.SessionId).Should().Equal(sessions[4].Id, sessions[3].Id, sessions[2].Id);
    }

    [Fact]
    public void FindInsights_Should_DropInsights_When_TheirSettingIsAlreadyEnabled()
    {
        var sessions = Enumerable.Range(0, 2).Select(_ => Session()).ToArray();
        CostSessionInput[] inputs = [.. sessions.Select((session, index) => new CostSessionInput(session, [Record(session, index)], []))];
        var analyzer = new CostAnalyzer(
            [new EverySessionRule(VerboseCommandOutputRule.Kind), new EverySessionRule(VerboseResponsesRule.Kind), new EverySessionRule("test")],
            new ModelPricing());

        var insights = analyzer.FindInsights(inputs, [], new HashSet<CostInsightSetting> { CostInsightSetting.CompactCommandOutput });

        insights.Select(insight => insight.Kind).Distinct().Should().BeEquivalentTo([VerboseResponsesRule.Kind, "test"]);
    }

    private sealed class EverySessionRule(string kind) : ICostInsightRule
    {
        public IEnumerable<CostInsight> Evaluate(CostInsightContext context) =>
            context.Sessions.Select(input => new CostInsight(kind, CostInsightSeverity.Low, input.Session.Id, "t", "d", null, true));
    }
}
