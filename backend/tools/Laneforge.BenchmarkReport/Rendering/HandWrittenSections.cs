namespace Laneforge.BenchmarkReport.Rendering;

internal sealed class HandWrittenSections
{
    public const string Todo = "TODO";
    public const string VerdictPrefix = "**Verdict:** ";
    public const string WhatChangedHeading = "## What changed";

    private readonly Dictionary<string, string> _refs;

    private HandWrittenSections(string verdict, string? tail, Dictionary<string, string> refs)
    {
        Verdict = verdict;
        Tail = tail;
        _refs = refs;
    }

    public string Verdict { get; }

    public string? Tail { get; }

    public static HandWrittenSections Parse(string? existing)
    {
        if (string.IsNullOrWhiteSpace(existing))
        {
            return new HandWrittenSections(Todo, null, new Dictionary<string, string>(StringComparer.Ordinal));
        }

        var text = existing.Replace("\r\n", "\n", StringComparison.Ordinal);
        var lines = text.Split('\n');
        var verdict = lines.FirstOrDefault(line => line.StartsWith(VerdictPrefix, StringComparison.Ordinal))?[VerdictPrefix.Length..].Trim() ?? Todo;
        var tailStart = text.IndexOf(WhatChangedHeading, StringComparison.Ordinal);
        var tail = tailStart < 0 ? null : text[tailStart..].TrimEnd() + "\n";
        var refs = new Dictionary<string, string>(StringComparer.Ordinal);
        var measurement = tailStart < 0 ? lines : text[..tailStart].Split('\n');
        foreach (var line in measurement)
        {
            if (!line.StartsWith("| ", StringComparison.Ordinal))
            {
                continue;
            }

            var cells = line.Trim().Trim('|').Split('|').Select(cell => cell.Trim()).ToArray();
            if (cells.Length > 2 && cells[0].StartsWith('`') && cells[0].EndsWith('`'))
            {
                refs[cells[0].Trim('`')] = cells[^1];
            }
        }

        return new HandWrittenSections(verdict, tail, refs);
    }

    public string RefFor(string scenarioCase) => _refs.TryGetValue(scenarioCase, out var reference) && reference.Length > 0 ? reference : Todo;
}
