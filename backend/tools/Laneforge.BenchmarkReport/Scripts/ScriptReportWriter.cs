using System.Globalization;
using System.Text;
using Laneforge.BenchmarkReport.Rendering;

namespace Laneforge.BenchmarkReport.Scripts;

internal static class ScriptReportWriter
{
    private const string DefaultTail = """
        ## What changed

        | Ref | Change | Issue | Commit |
        |:-:|---|---|---|

        **Trade-offs:** TODO

        """;

    public static string Render(ScriptMeasurement measurement, ScriptSide side, ScriptTargets targets, string? existing)
    {
        var measured = ScriptReportState.From(measurement);
        var before = side == ScriptSide.Before ? measured : ScriptReportState.Read(existing, ScriptSide.Before);
        var after = side == ScriptSide.After ? measured : ScriptReportState.Read(existing, ScriptSide.After);
        var handWritten = HandWrittenSections.Parse(existing);
        var text = new StringBuilder();
        Line(text, $"# {measurement.Title}");
        Line(text);
        Line(text, $"{HandWrittenSections.VerdictPrefix}{handWritten.Verdict}");
        Line(text);
        Line(text, "**Target:** per case in the table; the reasons are in `targets.md`.");
        Line(text);
        Line(text, "| | Before | After |");
        Line(text, "|---|---|---|");
        Line(text, $"| Code | {before.Code} | {after.Code} |");
        Line(text, $"| Entry | {before.Entry} | {after.Entry} |");
        Line(text);
        Line(text, $"Machine: {measurement.Machine}");
        Line(text, $"Input: {measurement.Input}");
        Line(text);
        Line(text, "| Case | Before | After | Change | Target | Target share | |");
        Line(text, "|---|---:|---:|---:|---:|---:|:-:|");
        foreach (var entry in measurement.Cases)
        {
            Line(text, Row(targets.Require(entry), before.Cases.GetValueOrDefault(entry.Name), after.Cases.GetValueOrDefault(entry.Name)));
        }

        Line(text);
        Line(text, "✅ better · ➖ within ±5% · ❌ worse · 🟢 < 50% of target · 🟡 50-100% · 🔴 over target");
        Line(text);
        text.Append(handWritten.Tail ?? DefaultTail.ReplaceLineEndings("\n"));
        return text.ToString();
    }

    private static string Row(ScriptTarget target, ScriptCase? before, ScriptCase? after)
    {
        var current = after ?? before;
        var change = before is { Value: > 0 } && after is not null
            ? string.Create(CultureInfo.InvariantCulture, $"{(after.Value - before.Value) / before.Value * 100:+0;-0;0}% {Indicator.Change(before.Value, after.Value)}")
            : ScriptReportState.Missing;
        var share = current is null
            ? ScriptReportState.Missing
            : string.Create(CultureInfo.InvariantCulture, $"{current.Value / target.Value * 100:0}%");
        var indicator = current is null ? string.Empty : Indicator.Target(current.Value, target.Value);
        return $"| `{target.Case}` | {Value(before)} | {Value(after)} | {change} | {ScriptValue.Format(target.Value, target.Unit)} | {share} | {indicator} |";
    }

    private static string Value(ScriptCase? measured) =>
        measured is null ? ScriptReportState.Missing : ScriptValue.Format(measured.Value, measured.Unit);

    private static void Line(StringBuilder text, string line = "") => text.Append(line).Append('\n');
}
