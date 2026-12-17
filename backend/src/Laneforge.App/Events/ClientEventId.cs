using System.Globalization;

namespace Laneforge.App.Events;

internal static class ClientEventId
{
    public static string Format(string epoch, long sequence) => string.Create(CultureInfo.InvariantCulture, $"{epoch}-{sequence}");

    public static bool TryParse(ReadOnlySpan<char> value, ReadOnlySpan<char> epoch, out long sequence)
    {
        sequence = 0;
        if (value.Length <= epoch.Length + 1
            || !value.StartsWith(epoch, StringComparison.Ordinal)
            || value[epoch.Length] != '-')
        {
            return false;
        }

        return long.TryParse(value[(epoch.Length + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out sequence)
               && sequence > 0;
    }
}
