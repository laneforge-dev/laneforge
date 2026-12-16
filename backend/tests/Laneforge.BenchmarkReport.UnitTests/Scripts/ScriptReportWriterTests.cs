using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Scripts;

namespace Laneforge.BenchmarkReport.UnitTests.Scripts;

public sealed class ScriptReportWriterTests
{
    private const string Targets = """
        | Scenario | Case | Target | Reason |
        |---|---|---|---|
        | OtherBenchmarks | * | 5 ms | unrelated |

        | Case | Target | Reason |
        |---|---|---|
        | `Start` | 1,000 ms | the window opens |
        | `Memory` | 200 MB | it stays in the background |
        """;

    [Fact]
    public void Before_side_leaves_the_after_column_open()
    {
        var text = Render(Measurement("old", 800, 150), ScriptSide.Before, null);

        text.Should().Contain("| Code | old | — |");
        text.Should().Contain("| `Start` | 800 ms | — | — | 1,000 ms | 80% | 🟡 |");
        text.Should().Contain("**Verdict:** TODO");
    }

    [Fact]
    public void After_side_keeps_before_values_and_written_sections()
    {
        var first = Render(Measurement("old", 800, 150), ScriptSide.Before, null)
            .Replace("**Verdict:** TODO", "**Verdict:** Starts in time.", StringComparison.Ordinal)
            .Replace("**Trade-offs:** TODO", "**Trade-offs:** none", StringComparison.Ordinal);

        var text = Render(Measurement("new", 400, 180.5), ScriptSide.After, first);

        text.Should().Contain("| Code | old | new |");
        text.Should().Contain("| `Start` | 800 ms | 400 ms | -50% ✅ | 1,000 ms | 40% | 🟢 |");
        text.Should().Contain("| `Memory` | 150 MB | 180 MB | +20% ❌ | 200 MB | 90% | 🟡 |");
        text.Should().Contain("**Verdict:** Starts in time.");
        text.Should().Contain("**Trade-offs:** none");
    }

    [Fact]
    public void Case_without_target_is_rejected()
    {
        var measurement = Measurement("old", 1, 1) with { Cases = [new ScriptCase("Unknown", 1, "ms")] };

        FluentActions.Invoking(() => Render(measurement, ScriptSide.Before, null)).Should().Throw<ReportException>();
    }

    private static string Render(ScriptMeasurement measurement, ScriptSide side, string? existing) =>
        ScriptReportWriter.Render(measurement, side, ScriptTargets.Parse(Targets), existing);

    private static ScriptMeasurement Measurement(string code, double start, double memory) => ScriptMeasurement.Parse(
        FormattableString.Invariant($"title=Title\ncode={code}\nentry=script\nmachine=Machine\ninput=Input\ncase=Start|{start}|ms\ncase=Memory|{memory}|MB\n"));
}
