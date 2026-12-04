using Laneforge.Core.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;
using Laneforge.Core.Pricing;
using static Laneforge.Core.UnitTests.Tests.CostAnalysis.CostTestData;

namespace Laneforge.Core.UnitTests.Tests.CostAnalysis;

public sealed class CostAggregatorTests
{
    [Fact]
    public void Summarize_Should_GroupByLocalDayLaneRepositoryAndModel()
    {
        var repository = Guid.NewGuid();
        var lane = Guid.NewGuid();
        var laned = Session(repository, lane);
        var loose = Session();
        CostSessionInput[] inputs =
        [
            new(laned, [
                Record(laned, 1.0, Usage(output: 100), new DateTimeOffset(2026, 11, 24, 23, 30, 0, TimeSpan.Zero)),
                Record(laned, 0.5, Usage("gpt-5-codex", cached: 400), new DateTimeOffset(2026, 11, 25, 8, 0, 0, TimeSpan.Zero), estimated: true)
            ], []),
            new(loose, [Record(loose, null, Usage("mystery-model"))], [])
        ];

        var summary = CostAggregator.Summarize(inputs, TimeSpan.FromHours(1), new ModelPricing());

        summary.TotalUsd.Should().Be(1.5);
        summary.EstimatedUsd.Should().Be(0.5);
        summary.UnpricedModels.Should().Equal("mystery-model");
        summary.UnpricedTokens.Should().Be(1100);
        summary.CachedInputTokens.Should().Be(400);
        summary.Days.Select(day => day.Key).Should().Equal("2026-11-25");
        summary.Lanes.Select(bucket => (bucket.Key, bucket.CostUsd)).Should().Equal((lane.ToString(), 1.5), (CostAggregator.NoKey, 0d));
        summary.Repositories[0].Should().Be(new CostBucket(repository.ToString(), 1.5, 0.5, 2600, 1, null));
        summary.Models.Select(bucket => bucket.Key).Should().Equal("claude-sonnet-5-5", "gpt-5-codex", "mystery-model");
    }

    [Fact]
    public void Summarize_Should_IncludeCreditsOnlyForCodexUsageWithKnownRates()
    {
        var codex = Session() with { Vendor = AgentVendor.Codex };
        var claude = Session();
        var usage = Usage("gpt-6.2-sol", input: 1_000_000, output: 0);

        var summary = CostAggregator.Summarize(
            [
                new(codex, [Record(codex, 4, usage), Record(codex, null, Usage("unknown"))], []),
                new(claude, [Record(claude, 4, usage)], [])
            ],
            TimeSpan.Zero,
            new ModelPricing());

        summary.CodexCredits.Should().Be(50);
        summary.Models.Single(bucket => bucket.Key == "gpt-6.2-sol").CodexCredits.Should().Be(50);
        summary.Models.Single(bucket => bucket.Key == "unknown").CodexCredits.Should().BeNull();
    }

    [Fact]
    public void Summarize_Should_SplitObservedSessionAcrossRepositoryBranches()
    {
        var repository = Guid.NewGuid();
        var storedLane = new StoredLane(Guid.NewGuid(), repository, "login", "lf/login", "/repo/login", Now);
        var session = Session(repository);
        CostSessionInput[] inputs =
        [
            new(session,
            [
                Record(session, 2) with { Branch = "lf/login", RepositoryId = repository },
                Record(session, 3) with { Branch = "experiment", RepositoryId = repository }
            ], [])
        ];

        var summary = CostAggregator.Summarize(inputs, TimeSpan.Zero, new ModelPricing(), new CostLaneLookup([storedLane]));

        summary.Lanes.Select(bucket => (bucket.Key, bucket.CostUsd)).Should().Equal(
            ($"{repository}:experiment", 3d),
            (storedLane.Id.ToString(), 2d));
    }

    [Fact]
    public void CompareOptimizations_Should_CompareManagedUsageForTheSameModel()
    {
        var concise = Session() with { Kind = AgentSessionKind.Managed, ConciseResponses = true };
        var optimized = Session() with
        {
            Kind = AgentSessionKind.Managed,
            ConciseResponses = true,
            CompactCommandOutput = true
        };
        var standard = Session() with { Kind = AgentSessionKind.Managed };
        var partial = Session() with { Kind = AgentSessionKind.Managed, CompactCommandOutput = true };
        var observed = Session();
        var comparison = CostAggregator.CompareOptimizations(
            [
                new(concise, [Record(concise, null, Usage(output: 20)), Record(concise, null, Usage(output: 40))], []),
                new(optimized, [Record(optimized, null, Usage(output: 10))], []),
                new(standard, [Record(standard, null, Usage("claude-sonnet-5-5-20261125", output: 100))], []),
                new(partial, [Record(partial, null, Usage(output: 500))], []),
                new(observed, [Record(observed, null, Usage(output: 2_000))], [])
            ],
            new ModelPricing());

        comparison.Should().Equal(new OptimizationComparison(AgentVendor.ClaudeCode, "claude-sonnet-5-5", 1, 100, 3, 70d / 3, 1, 10));
    }

    [Fact]
    public void BuildInputs_Should_KeepOnlyEventsInsidePeriod_And_PreferOccurredAt()
    {
        var session = Session();
        var inside = new AgentEvent(AgentEventKind.Usage, CostUsd: 2, Usage: Usage() with { OccurredAt = Now.AddHours(-1) }, CostSource: CostSource.Estimated);
        var tooOld = new AgentEvent(AgentEventKind.Usage, CostUsd: 5, Usage: Usage() with { OccurredAt = Now.AddDays(-10) });
        var read = Read("/repo/a.cs", "t1");

        var inputs = CostAnalyzer.BuildInputs(
            [session],
            [(session.Id, inside, Now), (session.Id, tooOld, Now), (session.Id, read, Now.AddMinutes(-5))],
            Now.AddDays(-1),
            Now.AddMinutes(1));

        inputs.Should().ContainSingle();
        inputs[0].Records.Should().ContainSingle().Which.Should().Be(new CostRecord(session.Id, Now.AddHours(-1), inside.Usage, 2, true));
        inputs[0].Activity.Should().Equal(read);
    }

    [Fact]
    public void Summarize_Should_GroupByLocalHour()
    {
        var session = Session();
        CostSessionInput[] inputs =
        [
            new(session, [
                Record(session, 1.0, Usage(), new DateTimeOffset(2026, 11, 25, 9, 10, 0, TimeSpan.Zero)),
                Record(session, 2.0, Usage(), new DateTimeOffset(2026, 11, 25, 9, 50, 0, TimeSpan.Zero)),
                Record(session, 4.0, Usage(), new DateTimeOffset(2026, 11, 25, 10, 5, 0, TimeSpan.Zero))
            ], [])
        ];

        var summary = CostAggregator.Summarize(inputs, TimeSpan.FromHours(1), new ModelPricing());

        summary.Hours.Select(bucket => (bucket.Key, bucket.CostUsd)).Should().Equal(("2026-11-25T10", 3.0), ("2026-11-25T11", 4.0));
    }

    [Fact]
    public void RetryCostUsd_Should_SumUsageAfterFailedToolResultOrRetry()
    {
        var session = Session();
        (Guid, AgentEvent, DateTimeOffset)[] events =
        [
            (session.Id, new AgentEvent(AgentEventKind.Usage, CostUsd: 1.0, Usage: Usage()), Now),
            (session.Id, new AgentEvent(AgentEventKind.ToolResult, ToolUseId: "a", IsError: true), Now),
            (session.Id, new AgentEvent(AgentEventKind.Usage, CostUsd: 2.0, Usage: Usage()), Now),
            (session.Id, new AgentEvent(AgentEventKind.ToolResult, ToolUseId: "b"), Now),
            (session.Id, new AgentEvent(AgentEventKind.Usage, CostUsd: 4.0, Usage: Usage()), Now),
            (session.Id, new AgentEvent(AgentEventKind.Retry), Now),
            (session.Id, new AgentEvent(AgentEventKind.Usage, CostUsd: 8.0, Usage: Usage()), Now)
        ];

        var inputs = CostAnalyzer.BuildInputs([session], events, Now.AddHours(-1), Now.AddHours(1));

        CostAggregator.RetryCostUsd(inputs).Should().Be(10.0);
    }

    [Fact]
    public void OneShotEditRate_Should_CountFilesEditedOncePerTurn()
    {
        var session = Session();
        AgentEvent Change(string path) => new(AgentEventKind.FileChange, FilePath: path);
        CostSessionInput[] inputs =
        [
            new(session, [], [
                new AgentEvent(AgentEventKind.Prompt),
                Change("a.cs"), Change("b.cs"), Change("b.cs"),
                new AgentEvent(AgentEventKind.Prompt),
                Change("b.cs"), Change("c.cs")
            ])
        ];

        CostAggregator.OneShotEditRate(inputs).Should().BeApproximately(0.75, 0.0001);
        CostAggregator.OneShotEditRate([new CostSessionInput(session, [], [])]).Should().BeNull();
    }
}
