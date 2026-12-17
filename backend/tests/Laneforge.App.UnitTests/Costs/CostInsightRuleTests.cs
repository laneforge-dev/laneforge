using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Costs.Insights;
using Laneforge.App.Costs.Insights.Rules;
using Laneforge.App.Costs.Pricing;
using Laneforge.Common;
using Laneforge.Common.Abstraction.Paths;
using Microsoft.Extensions.DependencyInjection;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Sessions.Models;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Costs;

public sealed class CostInsightRuleTests
{
    private static readonly ModelPricing Pricing = new();
    private static readonly IPathRules PathRules = new ServiceCollection().AddCommon().BuildServiceProvider().GetRequiredService<IPathRules>();

    [Fact]
    public void Low_cache_flags_little_cached_input()
    {
        var session = ACostSession();
        var low = ACostInput(session, Many(5, () => ACostRecord(input: 200_000, cached: 50_000)));
        var good = ACostInput(ACostSession(), Many(5, () => ACostRecord(input: 1_000, cached: 30_000)));

        var insight = Evaluate(new LowCacheRule(), low).Should().ContainSingle().Subject;
        insight.Kind.Should().Be("lowCache");
        insight.SavingsUsd.Should().BeGreaterThan(0);
        Evaluate(new LowCacheRule(), good).Should().BeEmpty();
    }

    [Fact]
    public void Rereads_flag_the_same_file_read_often()
    {
        CostActivity[] reads = [.. Enumerable.Range(0, 7).Select(index => ARead("/repo/src/app.ts", $"r{index}"))];

        var insight = Evaluate(new RereadRule(), ACostInput(ACostSession(), [], reads)).Should().ContainSingle().Subject;

        insight.Detail.Should().Contain("app.ts 7 times");
        insight.Measured.Should().BeFalse();
        Evaluate(new RereadRule(), ACostInput(ACostSession(), [], reads[..3])).Should().BeEmpty();
    }

    [Fact]
    public void Rereads_count_codex_reads_by_category()
    {
        CostActivity[] reads = [.. Enumerable.Range(0, 7).Select(index => ARead("/repo/a.cs", $"r{index}", "read_file"))];

        Evaluate(new RereadRule(), ACostInput(ACostSession(agentId: "codex"), [], reads)).Should().ContainSingle();
    }

    [Fact]
    public void Failing_loop_flags_the_same_call_failing_three_times()
    {
        List<CostActivity> activity = [];
        for (var index = 0; index < 3; index++)
        {
            activity.Add(ACostActivity(CostActivityKind.ToolStarted, index * 2, $"b{index}", "Bash", AgentToolCategory.Command, "{\"command\":\"npm test\"}"));
            activity.Add(ACostActivity(CostActivityKind.ToolFinished, index * 2 + 1, $"b{index}", isError: true));
        }

        Evaluate(new FailingLoopRule(), ACostInput(ACostSession(), [], activity)).Should().ContainSingle().Which.Detail.Should().Contain("Bash call failed 3 times");

        activity.Insert(3, ACostActivity(CostActivityKind.ToolFinished, 2, "b0"));
        Evaluate(new FailingLoopRule(), ACostInput(ACostSession(), [], activity)).Should().BeEmpty();
    }

    [Fact]
    public void Big_context_flags_a_nearly_full_active_session()
    {
        var full = ACostInput(ACostSession(status: AgentSessionStatusContract.Idle), [ACostRecord(context: 180_000, window: 200_000)]);
        var heavy = ACostInput(ACostSession(), Many(3, () => ACostRecord(input: 10_000, cached: 190_000, output: 1_000)));

        Evaluate(new BigContextRule(), full).Should().ContainSingle().Which.Kind.Should().Be("contextFull");
        Evaluate(new BigContextRule(), heavy).Should().ContainSingle().Which.Kind.Should().Be("bigContext");
    }

    [Fact]
    public void Cost_outlier_flags_a_session_twice_as_expensive_as_its_peers()
    {
        var repository = Guid.NewGuid();
        double[] costs = [1, 1.2, 0.8, 6];
        CostSessionInput[] inputs = [.. costs.Select(cost => ACostInput(ACostSession(repository), [ACostRecord(costUsd: cost)]))];

        var insight = new CostOutlierRule().Evaluate(new CostInsightContext(inputs, Pricing, [])).Should().ContainSingle().Subject;

        insight.SessionId.Should().Be(inputs[3].Session.SessionId);
    }

    [Theory]
    [InlineData("Read", "claude-code")]
    [InlineData("read_file", "codex")]
    public void Read_edit_ratio_flags_more_edits_than_reads_for_every_agent(string readTool, string agentId)
    {
        List<CostActivity> activity = [.. Enumerable.Range(0, 10).Select(index => ACostActivity(CostActivityKind.FileChanged, index, filePath: $"/repo/{index}.cs"))];
        activity.Add(ARead("/repo/a.cs", "r", readTool));

        Evaluate(new ReadEditRatioRule(), ACostInput(ACostSession(agentId: agentId), [], activity)).Should().ContainSingle().Which.Kind.Should().Be("editsBeforeReading");
    }

    [Fact]
    public void Long_context_price_reports_the_premium()
    {
        var input = ACostInput(ACostSession(), Many(2, () => ACostRecord(costUsd: 2, model: "claude-sonnet-4-5", input: 250_000, output: 20_000)));

        var insight = Evaluate(new LongContextPriceRule(), input).Should().ContainSingle().Subject;

        insight.SavingsUsd.Should().BeApproximately(2 * (250_000 * 3e-6 + 20_000 * 7.5e-6), 1e-9);
    }

    [Fact]
    public void Smaller_model_flags_opus_with_only_short_answers()
    {
        var session = ACostSession();
        var input = ACostInput(session, Many(6, () => ACostRecord(costUsd: 1, model: "claude-opus-5-5", input: 50_000, output: 100)));
        var edited = ACostInput(ACostSession(), Many(6, () => ACostRecord(costUsd: 1, model: "claude-opus-5-5", input: 50_000, output: 100)), [ACostActivity(CostActivityKind.FileChanged, filePath: "/a")]);

        Evaluate(new SmallerModelRule(), input).Should().ContainSingle().Which.SavingsUsd.Should().BeGreaterThan(5);
        Evaluate(new SmallerModelRule(), edited).Should().BeEmpty();
    }

    [Fact]
    public void Duplicate_work_flags_two_overlapping_lanes_that_both_cost()
    {
        var repository = Guid.NewGuid();
        CostSessionInput[] inputs =
        [
            ACostInput(ACostSession(repository, cwd: "/wt/one"), [ACostRecord(costUsd: 1)]),
            ACostInput(ACostSession(repository, cwd: "/wt/two/src"), [ACostRecord(costUsd: 2)])
        ];
        CostLaneOverlap[] overlaps = [new(repository, ["one", "two"], ["/wt/one", "/wt/two"], 3)];

        var insight = new DuplicateWorkRule(PathRules).Evaluate(new CostInsightContext(inputs, Pricing, overlaps)).Should().ContainSingle().Subject;

        insight.Detail.Should().Contain("one and two change 3 of the same files");
    }

    [Theory]
    [InlineData("Bash")]
    [InlineData("shell")]
    public void Verbose_command_output_flags_large_command_results(string toolName)
    {
        CostActivity[] activity =
        [
            .. Enumerable.Range(0, 3).SelectMany(index => new[]
            {
                ACostActivity(CostActivityKind.ToolStarted, index * 2, $"c{index}", toolName, AgentToolCategory.Command, "{\"command\":\"dotnet test\"}"),
                ACostActivity(CostActivityKind.ToolFinished, index * 2 + 1, $"c{index}", resultLength: 8000)
            })
        ];

        var insight = Evaluate(new VerboseCommandOutputRule(), ACostInput(ACostSession(), [], activity)).Should().ContainSingle().Subject;

        insight.Kind.Should().Be(VerboseCommandOutputRule.Kind);
        CostInsightSettings.For(insight.Kind).Should().Be(CostInsightSettingContract.CompactCommandOutput);
        Evaluate(new VerboseCommandOutputRule(), ACostInput(ACostSession(compact: true), [], activity)).Should().BeEmpty();
        Evaluate(new VerboseCommandOutputRule(), ACostInput(ACostSession(), [], activity[..4])).Should().BeEmpty();
    }

    [Fact]
    public void Verbose_responses_flag_output_above_concise_sessions_on_the_same_model()
    {
        CostSessionInput[] inputs =
        [
            ACostInput(ACostSession(concise: true), Many(3, () => ACostRecord(output: 100))),
            ACostInput(ACostSession(), Many(3, () => ACostRecord(output: 300))),
            ACostInput(ACostSession(), Many(3, () => ACostRecord(output: 110)))
        ];

        var insight = new VerboseResponsesRule().Evaluate(new CostInsightContext(inputs, Pricing, [])).Should().ContainSingle().Subject;

        insight.SessionId.Should().Be(inputs[1].Session.SessionId);
        CostInsightSettings.For(insight.Kind).Should().Be(CostInsightSettingContract.ConciseResponses);
        CostInsightSettings.For("lowCache").Should().BeNull();
    }

    private static List<CostInsight> Evaluate(ICostInsightRule rule, CostSessionInput input) =>
        [.. rule.Evaluate(new CostInsightContext([input], Pricing, []))];
}
