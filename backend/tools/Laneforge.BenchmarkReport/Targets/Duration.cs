using System.Globalization;

namespace Laneforge.BenchmarkReport.Targets;

internal static class Duration
{
    public static double Parse(string text)
    {
        var trimmed = text.Trim();
        var split = 0;
        while (split < trimmed.Length && (char.IsDigit(trimmed[split]) || trimmed[split] is '.' or ','))
        {
            split++;
        }

        if (split == 0 || !double.TryParse(trimmed[..split].Replace(",", "", StringComparison.Ordinal), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"'{text}' is not a duration");
        }

        return trimmed[split..].Trim() switch
        {
            "ns" => value,
            "μs" or "µs" or "us" => value * 1_000,
            "ms" => value * 1_000_000,
            "s" => value * 1_000_000_000,
            var unit => throw new FormatException($"'{unit}' is not a duration unit in '{text}'")
        };
    }

    public static string Format(double nanoseconds)
    {
        var divisor = nanoseconds switch
        {
            >= 1_000_000_000 => 1_000_000_000d,
            >= 1_000_000 => 1_000_000d,
            >= 1_000 => 1_000d,
            _ => 1d
        };
        var unit = divisor switch
        {
            1_000_000_000d => "s",
            1_000_000d => "ms",
            1_000d => "μs",
            _ => "ns"
        };
        return $"{Significant(nanoseconds / divisor)} {unit}";
    }

    private static string Significant(double value) => value switch
    {
        >= 100 => value.ToString("N0", CultureInfo.InvariantCulture),
        >= 10 => value.ToString("N1", CultureInfo.InvariantCulture),
        _ => value.ToString("N2", CultureInfo.InvariantCulture)
    };
}
