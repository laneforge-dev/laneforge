using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.UnitTests.Reports;

public sealed class ScenarioJoinTests
{
    [Fact]
    public void Joins_both_sides_by_class_method_and_parameters()
    {
        ScenarioResult[] before = [Results.Of("ApplierBenchmarks", "Apply", 100, parameters: "Events=1"), Results.Of("ApplierBenchmarks", "Apply", 900, parameters: "Events=64")];
        ScenarioResult[] after = [Results.Of("ApplierBenchmarks", "Apply", 40, parameters: "Events=64"), Results.Of("ApplierBenchmarks", "Apply", 50, parameters: "Events=1")];

        var joined = ScenarioJoin.Join(before, after, ScenarioManifest.Empty);

        joined.Should().HaveCount(2);
        joined.Single(row => row.Key.Parameters == "Events=64").Before!.MedianNanoseconds.Should().Be(900);
        joined.Single(row => row.Key.Parameters == "Events=1").Before!.MedianNanoseconds.Should().Be(100);
    }

    [Fact]
    public void Missing_baseline_fails_the_report()
    {
        var act = () => ScenarioJoin.Join([], [Results.Of("ParserBenchmarks", "Parse", 10)], ScenarioManifest.Empty);

        act.Should().Throw<ReportException>().WithMessage("missing baseline for ParserBenchmarks.Parse");
    }

    [Fact]
    public void Missing_after_side_fails_the_report()
    {
        var act = () => ScenarioJoin.Join([Results.Of("ParserBenchmarks", "Old", 10)], [], ScenarioManifest.Empty);

        act.Should().Throw<ReportException>().WithMessage("missing after side for ParserBenchmarks.Old");
    }

    [Fact]
    public void A_class_marked_new_needs_no_baseline()
    {
        var manifest = new ScenarioManifest([Results.Manifest("GuardBenchmarks", newInIssue: 88)]);

        var joined = ScenarioJoin.Join([], [Results.Of("GuardBenchmarks", "Check", 10)], manifest);

        joined.Should().ContainSingle().Which.NewInIssue.Should().Be(88);
    }

    [Fact]
    public void A_method_marked_new_needs_no_baseline_while_its_siblings_do()
    {
        var manifest = new ScenarioManifest([Results.Manifest("ParserBenchmarks", newMethods: new Dictionary<string, int> { ["EnvelopeOnly"] = 85 })]);
        ScenarioResult[] after = [Results.Of("ParserBenchmarks", "Parse", 10), Results.Of("ParserBenchmarks", "EnvelopeOnly", 5)];

        var act = () => ScenarioJoin.Join([], after, manifest);

        act.Should().Throw<ReportException>().WithMessage("missing baseline for ParserBenchmarks.Parse");
    }
}
