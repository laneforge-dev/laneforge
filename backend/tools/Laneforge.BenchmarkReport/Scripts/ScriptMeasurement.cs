using System.Globalization;
using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Scripts;

internal sealed record ScriptMeasurement(
    string Title,
    string Code,
    string Entry,
    string Machine,
    string Input,
    IReadOnlyList<ScriptCase> Cases)
{
    private const string CaseKey = "case";

    public static ScriptMeasurement Parse(string text)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        List<ScriptCase> cases = [];
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim().TrimStart('﻿');
            var separator = line.IndexOf('=', StringComparison.Ordinal);
            if (separator < 0)
            {
                continue;
            }

            var key = line[..separator];
            var value = line[(separator + 1)..];
            if (key != CaseKey)
            {
                values[key] = value;
                continue;
            }

            var parts = value.Split('|');
            if (parts.Length != 3)
            {
                throw new ReportException($"'{line}' is not a measured case");
            }

            cases.Add(new ScriptCase(parts[0], double.Parse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture), parts[2]));
        }

        return new ScriptMeasurement(Required("title"), Required("code"), Required("entry"), Required("machine"), Required("input"), cases);

        string Required(string key) => values.TryGetValue(key, out var value) ? value : throw new ReportException($"the measurement has no '{key}'");
    }
}
