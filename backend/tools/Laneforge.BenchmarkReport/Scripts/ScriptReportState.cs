namespace Laneforge.BenchmarkReport.Scripts;

internal sealed record ScriptReportState(
    string Code,
    string Entry,
    IReadOnlyDictionary<string, ScriptCase> Cases)
{
    public const string Missing = "—";

    private static readonly ScriptReportState Empty = new(Missing, Missing, new Dictionary<string, ScriptCase>(StringComparer.Ordinal));

    public static ScriptReportState From(ScriptMeasurement measurement) =>
        new(measurement.Code, measurement.Entry, measurement.Cases.ToDictionary(entry => entry.Name, StringComparer.Ordinal));

    public static ScriptReportState Read(string? existing, ScriptSide side)
    {
        if (existing is null)
        {
            return Empty;
        }

        var column = side == ScriptSide.Before ? 1 : 2;
        var code = Missing;
        var entry = Missing;
        var cases = new Dictionary<string, ScriptCase>(StringComparer.Ordinal);
        foreach (var rawLine in existing.Split('\n'))
        {
            var line = rawLine.Trim();
            var cells = line.Trim('|').Split('|').Select(cell => cell.Trim()).ToArray();
            if (!line.StartsWith('|') || cells.Length <= column)
            {
                continue;
            }

            if (cells[0] == "Code")
            {
                code = cells[column];
            }
            else if (cells[0] == "Entry")
            {
                entry = cells[column];
            }
            else if (cells[0].StartsWith('`') && cells[column] != Missing)
            {
                var name = cells[0].Trim('`');
                var (value, unit) = ScriptValue.Parse(cells[column]);
                cases[name] = new ScriptCase(name, value, unit);
            }
        }

        return new ScriptReportState(code, entry, cases);
    }
}
