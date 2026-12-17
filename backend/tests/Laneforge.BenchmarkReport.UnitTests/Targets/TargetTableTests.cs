using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Targets;

namespace Laneforge.BenchmarkReport.UnitTests.Targets;

public sealed class TargetTableTests
{
    private const string Markdown = """
        # Targets

        | Scenario | Case | Target (p50) | Reason |
        |---|---|---:|---|
        | RadarRefresherBenchmarks | * | 50 ms | runs on every watcher signal |
        | StoreCommitBenchmarks | * | 1 ms | every agent event commits |
        | StoreCommitBenchmarks | 64 | 5 ms | a full batch commits at once |
        | HookBenchmarks | `TurnStopped` | 500 μs | the agent waits |
        | ParserBenchmarks | * | 250 ns | per line |
        """;

    [Fact]
    public void Parses_rows_and_durations()
    {
        var table = TargetTable.Parse(Markdown);

        table.Rows.Should().HaveCount(5);
        table.Rows[0].MedianNanoseconds.Should().Be(50_000_000);
        table.Rows[3].MedianNanoseconds.Should().Be(500_000);
        table.Rows[4].MedianNanoseconds.Should().Be(250);
    }

    [Fact]
    public void Star_matches_every_case()
    {
        var table = TargetTable.Parse(Markdown);

        table.Find(new ScenarioKey("RadarRefresherBenchmarks", "Warm", "Lanes=30"))!.Value.Should().Be("50.0 ms");
    }

    [Fact]
    public void An_exact_case_wins_over_star()
    {
        var table = TargetTable.Parse(Markdown);

        table.Find(new ScenarioKey("StoreCommitBenchmarks", "Commit", "Inserts=64&Synchronous=NORMAL"))!.MedianNanoseconds.Should().Be(5_000_000);
        table.Find(new ScenarioKey("StoreCommitBenchmarks", "Commit", "Inserts=1&Synchronous=NORMAL"))!.MedianNanoseconds.Should().Be(1_000_000);
    }

    [Fact]
    public void A_method_name_is_a_case()
    {
        var table = TargetTable.Parse(Markdown);

        table.Find(new ScenarioKey("HookBenchmarks", "TurnStopped", ""))!.MedianNanoseconds.Should().Be(500_000);
        table.Find(new ScenarioKey("HookBenchmarks", "NoticeClosed", "")).Should().BeNull();
    }

    [Fact]
    public void A_scenario_without_row_fails()
    {
        var table = TargetTable.Parse(Markdown);

        var act = () => table.Require(new ScenarioKey("UnknownBenchmarks", "Run", ""));

        act.Should().Throw<ReportException>().WithMessage("no target for UnknownBenchmarks.Run");
    }
}
