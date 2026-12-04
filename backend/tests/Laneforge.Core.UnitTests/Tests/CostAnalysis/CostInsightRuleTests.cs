using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.CostAnalysis.Insights;
using Laneforge.Core.CostAnalysis.Models;
using Laneforge.Core.Pricing;
using static Laneforge.Core.UnitTests.Tests.CostAnalysis.CostTestData;

namespace Laneforge.Core.UnitTests.Tests.CostAnalysis;

public sealed class CostInsightRuleTests
{
    private static readonly ModelPricing Pricing = new();

    [Fact]
    public void LowCache_Should_Flag_When_LittleInputIsCached()
    {
        var session = Session();
        var low = Input(session, [.. Enumerable.Range(0, 5).Select(_ => Record(session, 0.1, Usage(input: 200_000, cached: 50_000)))]);
        var good = Input(session, [.. Enumerable.Range(0, 5).Select(_ => Record(session, 0.1, Usage(input: 1_000, cached: 30_000)))]);

        var insight = Evaluate(new LowCacheRule(), low).Should().ContainSingle().Subject;
        insight.Kind.Should().Be("lowCache");
        insight.SavingsUsd.Should().BeGreaterThan(0);
        Evaluate(new LowCacheRule(), good).Should().BeEmpty();
    }

    [Fact]
    public void Rereads_Should_Flag_When_SameFileIsReadOften()
    {
        var session = Session();
        AgentEvent[] reads = [.. Enumerable.Range(0, 7).Select(index => Read("/repo/src/app.ts", $"r{index}"))];

        var insight = Evaluate(new RereadRule(), Input(session, [], reads)).Should().ContainSingle().Subject;

        insight.Detail.Should().Contain("app.ts 7 times");
        insight.Measured.Should().BeFalse();
        Evaluate(new RereadRule(), Input(session, [], reads[..3])).Should().BeEmpty();
    }

    [Fact]
    public void FailingLoop_Should_Flag_When_SameCallFailsThreeTimesInARow()
    {
        var session = Session();
        List<AgentEvent> activity = [];
        for (var index = 0; index < 3; index++)
        {
            activity.Add(new AgentEvent(AgentEventKind.ToolUse, ToolName: "Bash", ToolUseId: $"b{index}", ToolInput: "{\"command\":\"npm test\"}"));
            activity.Add(new AgentEvent(AgentEventKind.ToolResult, ToolUseId: $"b{index}", IsError: true));
        }

        Evaluate(new FailingLoopRule(), Input(session, [], activity)).Should().ContainSingle().Which.Detail.Should().Contain("Bash call failed 3 times");

        activity.Insert(3, new AgentEvent(AgentEventKind.ToolResult, ToolUseId: "b0"));
        Evaluate(new FailingLoopRule(), Input(session, [], activity)).Should().BeEmpty();
    }

    [Fact]
    public void BigContext_Should_FlagFullContext_When_ActiveSessionIsNearlyFull()
    {
        var active = Session(status: AgentSessionStatus.Idle);
        var full = Input(active, [Record(active, 0.1, Usage(context: 180_000, window: 200_000))]);
        var stopped = Session();
        var heavy = Input(stopped, [.. Enumerable.Range(0, 3).Select(_ => Record(stopped, 0.1, Usage(input: 10_000, cached: 190_000, output: 1_000)))]);

        Evaluate(new BigContextRule(), full).Should().ContainSingle().Which.Kind.Should().Be("contextFull");
        Evaluate(new BigContextRule(), heavy).Should().ContainSingle().Which.Kind.Should().Be("bigContext");
    }

    [Fact]
    public void CostOutlier_Should_Flag_When_SessionCostsMoreThanTwiceItsPeers()
    {
        var repository = Guid.NewGuid();
        var sessions = Enumerable.Range(0, 4).Select(_ => Session(repository)).ToArray();
        double[] costs = [1, 1.2, 0.8, 6];
        CostSessionInput[] inputs = [.. sessions.Select((session, index) => Input(session, [Record(session, costs[index])]))];

        var insight = new CostOutlierRule().Evaluate(new CostInsightContext(inputs, Pricing, [])).Should().ContainSingle().Subject;

        insight.SessionId.Should().Be(sessions[3].Id);
    }

    [Fact]
    public void ReadEditRatio_Should_Flag_When_EditsOutnumberReads()
    {
        var session = Session();
        List<AgentEvent> activity = [.. Enumerable.Range(0, 10).Select(index => new AgentEvent(AgentEventKind.FileChange, FilePath: $"/repo/{index}.cs"))];
        activity.Add(Read("/repo/a.cs", "r"));

        Evaluate(new ReadEditRatioRule(), Input(session, [], activity)).Should().ContainSingle().Which.Kind.Should().Be("editsBeforeReading");
    }

    [Fact]
    public void LongContextPrice_Should_ReportPremium_When_CallsPassTheThreshold()
    {
        var session = Session();
        var input = Input(session, [.. Enumerable.Range(0, 2).Select(_ => Record(session, 2, Usage("claude-sonnet-4-5", input: 250_000, output: 20_000)))]);

        var insight = Evaluate(new LongContextPriceRule(), input).Should().ContainSingle().Subject;

        insight.SavingsUsd.Should().BeApproximately(2 * (250_000 * 3e-6 + 20_000 * 7.5e-6), 1e-9);
    }

    [Fact]
    public void SmallerModel_Should_Flag_When_OpusOnlyGivesShortAnswers()
    {
        var session = Session();
        var input = Input(session, [.. Enumerable.Range(0, 6).Select(_ => Record(session, 1, Usage("claude-opus-5-5", input: 50_000, output: 100)))]);

        var insight = Evaluate(new SmallerModelRule(), input).Should().ContainSingle().Subject;

        insight.SavingsUsd.Should().BeGreaterThan(5);
        Evaluate(new SmallerModelRule(), input with { Activity = [new AgentEvent(AgentEventKind.FileChange, FilePath: "/a")] }).Should().BeEmpty();
    }

    [Fact]
    public void DuplicateWork_Should_Flag_When_TwoOverlappingLanesBothCostMoney()
    {
        var repository = Guid.NewGuid();
        var first = Session(repository, cwd: "/wt/one");
        var second = Session(repository, cwd: "/wt/two/src");
        CostSessionInput[] inputs = [Input(first, [Record(first, 1)]), Input(second, [Record(second, 2)])];
        CostLaneOverlap[] overlaps = [new(repository, ["one", "two"], ["/wt/one", "/wt/two"], 3)];

        var insight = new DuplicateWorkRule(TestPlatform.PathRules).Evaluate(new CostInsightContext(inputs, Pricing, overlaps)).Should().ContainSingle().Subject;

        insight.Detail.Should().Contain("one and two change 3 of the same files");
    }

    [Fact]
    public void VerboseCommandOutput_Should_Flag_When_CommandResultsAreLargeWithoutCompactOutput()
    {
        var session = Session();
        AgentEvent[] activity =
        [
            .. Enumerable.Range(0, 3).SelectMany(index => new[]
            {
                new AgentEvent(AgentEventKind.ToolUse, ToolName: "Bash", ToolUseId: $"c{index}", ToolInput: "{\"command\":\"dotnet test\"}"),
                new AgentEvent(AgentEventKind.ToolResult, ToolUseId: $"c{index}", Text: new string('x', 8000))
            })
        ];

        var insight = Evaluate(new VerboseCommandOutputRule(), Input(session, [], activity)).Should().ContainSingle().Subject;

        insight.Kind.Should().Be(VerboseCommandOutputRule.Kind);
        CostInsightSettings.For(insight.Kind).Should().Be(CostInsightSetting.CompactCommandOutput);
        Evaluate(new VerboseCommandOutputRule(), Input(session with { CompactCommandOutput = true }, [], activity)).Should().BeEmpty();
        Evaluate(new VerboseCommandOutputRule(), Input(session, [], activity[..4])).Should().BeEmpty();
    }

    [Fact]
    public void VerboseResponses_Should_Flag_When_OutputExceedsConciseSessionsOnSameModel()
    {
        var concise = Session() with { ConciseResponses = true };
        var verbose = Session();
        var balanced = Session();
        CostSessionInput[] inputs =
        [
            Input(concise, [.. Enumerable.Range(0, 3).Select(_ => Record(concise, 0.1, Usage(output: 100)))]),
            Input(verbose, [.. Enumerable.Range(0, 3).Select(_ => Record(verbose, 0.1, Usage(output: 300)))]),
            Input(balanced, [.. Enumerable.Range(0, 3).Select(_ => Record(balanced, 0.1, Usage(output: 110)))])
        ];

        var insights = new VerboseResponsesRule().Evaluate(new CostInsightContext(inputs, Pricing, [])).ToArray();

        var insight = insights.Should().ContainSingle().Subject;
        insight.SessionId.Should().Be(verbose.Id);
        CostInsightSettings.For(insight.Kind).Should().Be(CostInsightSetting.ConciseResponses);
        CostInsightSettings.For("lowCache").Should().BeNull();
    }

    private static CostSessionInput Input(AgentSession session, IReadOnlyList<CostRecord> records, IReadOnlyList<AgentEvent>? activity = null) =>
        new(session, records, activity ?? []);

    private static List<CostInsight> Evaluate(ICostInsightRule rule, CostSessionInput input) =>
        [.. rule.Evaluate(new CostInsightContext([input], Pricing, []))];
}
