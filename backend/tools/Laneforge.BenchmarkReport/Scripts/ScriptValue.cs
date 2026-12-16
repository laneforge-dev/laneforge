using System.Globalization;
using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Scripts;

internal static class ScriptValue
{
    public static (double Value, string Unit) Parse(string text)
    {
        var parts = text.Trim().Split(' ', 2);
        return parts.Length == 2 && double.TryParse(parts[0], NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var value)
            ? (value, parts[1])
            : throw new ReportException($"'{text}' is not a value with a unit");
    }

    public static string Format(double value, string unit) =>
        string.Create(CultureInfo.InvariantCulture, $"{value.ToString(value >= 100 ? "N0" : "N1", CultureInfo.InvariantCulture)} {unit}");
}
