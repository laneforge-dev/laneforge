using Laneforge.BenchmarkReport.Rendering;
using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Targets;

namespace Laneforge.BenchmarkReport.UnitTests.Rendering;

public sealed class ResultFileWriterTests
{
    private static readonly MachineInfo Machine = new("Apple M5", "macOS 27.2.1", ".NET 10.0.15", "0.15.8");
    private static readonly TargetRow Target = new("SampleBenchmarks", "*", 1_000_000, "the user waits for it");

    [Fact]
    public void A_new_file_gets_placeholders()
    {
        var text = ResultFileWriter.Render(BeforeAfter(400_000), null);

        text.Should().Contain("**Verdict:** TODO");
        text.Should().Contain("**Trade-offs:** TODO");
        text.Should().Contain("| `Run` | 800 μs | 400 μs | -50% ✅ |");
        text.Should().Contain("**Indicator:** 🟢 After is 40% of target.");
        text.Should().Contain("| Code | `pre-69`, `Old.Run` | `69/86-s-sessions-live` (#86), `Sample.Run` |");
    }

    [Fact]
    public void A_rerun_keeps_the_hand_written_sections()
    {
        var first = ResultFileWriter.Render(BeforeAfter(400_000), null)
            .Replace("**Verdict:** TODO", "**Verdict:** 2x faster. Hooks answer sooner.", StringComparison.Ordinal)
            .Replace("| 🟢 | TODO |", "| 🟢 | 1 |", StringComparison.Ordinal)
            .Replace("| TODO | TODO | TODO | TODO |", "| 1 | Batch commits | #86 | feat(app): implement sessions, live sessions and hooks |", StringComparison.Ordinal)
            .Replace("**Trade-offs:** TODO", "**Trade-offs:** none\n\n**Notes:** measured twice.", StringComparison.Ordinal);

        var second = ResultFileWriter.Render(BeforeAfter(700_000), first);

        second.Should().Contain("**Verdict:** 2x faster. Hooks answer sooner.");
        second.Should().Contain("| 700 μs | -12% ✅ |");
        second.Should().Contain("| 🟡 | 1 |");
        second.Should().Contain("| 1 | Batch commits | #86 | feat(app): implement sessions, live sessions and hooks |");
        second.Should().Contain("**Trade-offs:** none");
        second.Should().Contain("**Notes:** measured twice.");
        second.Should().NotContain("TODO");
    }

    [Fact]
    public void A_new_function_renders_current_only()
    {
        var model = new ResultFileModel("Sample", "SampleBenchmarks", Results.Manifest("SampleBenchmarks", newInIssue: 88), null, Machine, true, 69,
            [new ResultRow(null, Results.Of("SampleBenchmarks", "Run", 600_000), 88, Target)]);

        var text = ResultFileWriter.Render(model, null);

        text.Should().Contain("| Before | none, new in #88 |");
        text.Should().Contain("**Follow-up:** TODO");
        text.Should().Contain("| `Run` | 600 μs | 0 B | 60% | 🟡 | TODO |");
    }

    private static ResultFileModel BeforeAfter(double after) =>
        new("Sample", "SampleBenchmarks", Results.Manifest("SampleBenchmarks"), new ClassManifest("SampleBenchmarks", "Sample", "Old.Run", 0, "", "", null, new Dictionary<string, int>()),
            Machine, true, 69, [new ResultRow(Results.Of("SampleBenchmarks", "Run", 800_000, 1024), Results.Of("SampleBenchmarks", "Run", after, 512), null, Target)]);
}
