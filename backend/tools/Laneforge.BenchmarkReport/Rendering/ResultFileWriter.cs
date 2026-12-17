using System.Globalization;
using System.Text;
using Laneforge.BenchmarkReport.Reports;
using Laneforge.BenchmarkReport.Targets;

namespace Laneforge.BenchmarkReport.Rendering;

internal static class ResultFileWriter
{
    public const string ChangeLegend = "✅ better · ➖ within ±5% · ❌ worse";
    public const string TargetLegend = "🟢 < 50% of target · 🟡 50-100% · 🔴 over target";

    public static string Render(ResultFileModel model, string? existing)
    {
        var sections = HandWrittenSections.Parse(existing);
        var text = new StringBuilder();
        var worst = model.Worst;
        text.Append("# ").Append(model.Title).Append("\n\n");
        text.Append(HandWrittenSections.VerdictPrefix).Append(sections.Verdict).Append("\n\n");
        text.Append("**Target:** ").Append(worst.Target.Value).Append(" p50, because ").Append(Sentence.Continue(worst.Target.Reason)).Append(".\n");
        text.Append("**Indicator:** ").Append(Indicator.Target(worst.After.MedianNanoseconds, worst.Target.MedianNanoseconds))
            .Append(" After is ").Append(Percent(worst.TargetShare)).Append(" of target");
        if (model.Rows.Count > 1)
        {
            text.Append(" (`").Append(worst.Case).Append("`, the highest share)");
        }

        text.Append(".\n\n");
        if (model.CurrentOnly)
        {
            RenderCurrentOnly(model, text, sections);
        }
        else
        {
            RenderBeforeAfter(model, text, sections);
        }

        text.Append('\n');
        text.Append(sections.Tail ?? DefaultTail(model.CurrentOnly));
        return text.ToString();
    }

    private static void RenderBeforeAfter(ResultFileModel model, StringBuilder text, HandWrittenSections sections)
    {
        text.Append("| | Before | After |\n|---|---|---|\n");
        text.Append("| Code | `pre-69`, `").Append(model.Before?.Code ?? HandWrittenSections.Todo).Append("` | ").Append(AfterCode(model)).Append(" |\n");
        text.Append("| Entry | `bench/baseline`, `").Append(model.Class).Append("` | `").Append(model.Class).Append("` |\n\n");
        AppendConditions(model, text);
        var counters = model.CounterNames;
        text.Append("| Case | Before | After | Change | Alloc before | Alloc after | Change |");
        foreach (var counter in counters)
        {
            text.Append(' ').Append(counter).Append(" before | ").Append(counter).Append(" after |");
        }

        text.Append(" Target share | | Ref |\n|---|---:|---:|---:|---:|---:|---:|");
        foreach (var unused in counters)
        {
            text.Append("---:|---:|");
        }

        text.Append("---:|:-:|:-:|\n");
        foreach (var row in model.Rows)
        {
            text.Append("| `").Append(row.Case).Append("` | ");
            if (row.Before is null)
            {
                var newIn = $"new in #{row.NewInIssue}";
                text.Append(newIn).Append(" | ").Append(Duration.Format(row.After.MedianNanoseconds)).Append(" | — | ")
                    .Append(newIn).Append(" | ").Append(Bytes.Format(row.After.AllocatedBytes)).Append(" | — |");
            }
            else
            {
                text.Append(Duration.Format(row.Before.MedianNanoseconds)).Append(" | ").Append(Duration.Format(row.After.MedianNanoseconds)).Append(" | ")
                    .Append(Change(row.Before.MedianNanoseconds, row.After.MedianNanoseconds)).Append(" | ")
                    .Append(Bytes.Format(row.Before.AllocatedBytes)).Append(" | ").Append(Bytes.Format(row.After.AllocatedBytes)).Append(" | ")
                    .Append(Change(row.Before.AllocatedBytes, row.After.AllocatedBytes)).Append(" |");
            }

            foreach (var counter in counters)
            {
                text.Append(' ').Append(Count(row.Before, counter)).Append(" | ").Append(Count(row.After, counter)).Append(" |");
            }

            text.Append(' ').Append(Percent(row.TargetShare)).Append(" | ").Append(Indicator.Target(row.After.MedianNanoseconds, row.Target.MedianNanoseconds))
                .Append(" | ").Append(sections.RefFor(row.Case)).Append(" |\n");
        }

        text.Append('\n').Append(ChangeLegend).Append(" · ").Append(TargetLegend).Append('\n');
    }

    private static void RenderCurrentOnly(ResultFileModel model, StringBuilder text, HandWrittenSections sections)
    {
        var issue = model.Rows[0].NewInIssue;
        text.Append("| | Current |\n|---|---|\n");
        text.Append("| Code | ").Append(AfterCode(model)).Append(" |\n");
        text.Append("| Entry | `").Append(model.Class).Append("` |\n");
        text.Append("| Before | none, new in #").Append(issue).Append(" |\n\n");
        AppendConditions(model, text);
        var counters = model.CounterNames;
        text.Append("| Case | Time | Alloc |");
        foreach (var counter in counters)
        {
            text.Append(' ').Append(counter).Append(" |");
        }

        text.Append(" Target share | | Ref |\n|---|---:|---:|");
        foreach (var unused in counters)
        {
            text.Append("---:|");
        }

        text.Append("---:|:-:|:-:|\n");
        foreach (var row in model.Rows)
        {
            text.Append("| `").Append(row.Case).Append("` | ").Append(Duration.Format(row.After.MedianNanoseconds)).Append(" | ")
                .Append(Bytes.Format(row.After.AllocatedBytes)).Append(" |");
            foreach (var counter in counters)
            {
                text.Append(' ').Append(Count(row.After, counter)).Append(" |");
            }

            text.Append(' ').Append(Percent(row.TargetShare)).Append(" | ").Append(Indicator.Target(row.After.MedianNanoseconds, row.Target.MedianNanoseconds))
                .Append(" | ").Append(sections.RefFor(row.Case)).Append(" |\n");
        }

        text.Append('\n').Append(TargetLegend).Append('\n');
    }

    private static void AppendConditions(ResultFileModel model, StringBuilder text)
    {
        var runtime = model.Machine.Runtime.StartsWith(".NET ", StringComparison.Ordinal) ? model.Machine.Runtime : $".NET {model.Machine.Runtime}";
        text.Append("Machine: ").Append(model.Machine.Processor).Append(", ").Append(model.Machine.OperatingSystem).Append(", ").Append(runtime)
            .Append(", BenchmarkDotNet ").Append(model.Machine.BenchmarkDotNet).Append(", MediumRun, ")
            .Append(model.IdleCheckPassed ? "CPU idle check passed" : "CPU idle check skipped").Append(".\n");
        text.Append("Input: ").Append((model.After?.Input ?? HandWrittenSections.Todo).TrimEnd('.')).Append("; generator seed ")
            .Append(model.Seed.ToString(CultureInfo.InvariantCulture)).Append(".\n\n");
    }

    private static string AfterCode(ResultFileModel model) =>
        model.After is null
            ? HandWrittenSections.Todo
            : $"`{model.After.Branch}` (#{model.After.Issue}), `{model.After.Code}`";

    private static string Change(double before, double after)
    {
        var indicator = Indicator.Change(before, after);
        if (before <= 0)
        {
            return after <= 0 ? $"0% {indicator}" : $"new {indicator}";
        }

        var change = (after - before) / before;
        var sign = change > 0 ? "+" : "";
        return $"{sign}{(change * 100).ToString("N0", CultureInfo.InvariantCulture)}% {indicator}";
    }

    private static string Count(ScenarioResult? result, string counter) =>
        result is not null && result.Counters.TryGetValue(counter, out var value) ? value.ToString("0.##", CultureInfo.InvariantCulture) : "—";

    private static string Percent(double share) =>
        share < 0.01 ? "<1%" : $"{(share * 100).ToString("N0", CultureInfo.InvariantCulture)}%";

    private static string DefaultTail(bool currentOnly) =>
        $"""
        {HandWrittenSections.WhatChangedHeading}

        | Ref | Change | Issue | Commit |
        |:-:|---|---|---|
        | TODO | TODO | TODO | TODO |

        **{(currentOnly ? "Follow-up" : "Trade-offs")}:** TODO

        """;
}
