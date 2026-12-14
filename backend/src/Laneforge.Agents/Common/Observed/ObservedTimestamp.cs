using System.Globalization;

namespace Laneforge.Agents.Common.Observed;

internal static class ObservedTimestamp
{
    public static DateTimeOffset? Parse(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed.ToUniversalTime()
            : null;
}
