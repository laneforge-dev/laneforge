using System.Globalization;
using Laneforge.App.Media.Models;

namespace Laneforge.App.Media;

internal readonly record struct MediaCursor(long EventSequence, Guid Id)
{
    private const char Separator = '_';

    public static MediaCursor From(SessionMediaRecord media) => new(media.EventSequence, media.Id);

    public static bool TryParse(string? value, out MediaCursor cursor)
    {
        cursor = default;
        var span = value.AsSpan();
        var separator = span.IndexOf(Separator);
        if (separator <= 0
            || span[(separator + 1)..].IndexOf(Separator) >= 0
            || !long.TryParse(span[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out var eventSequence)
            || !Guid.TryParseExact(span[(separator + 1)..], "N", out var mediaId))
        {
            return false;
        }

        cursor = new MediaCursor(eventSequence, mediaId);
        return true;
    }

    public string Format() => string.Create(CultureInfo.InvariantCulture, $"{EventSequence}{Separator}{Id:N}");

    public bool Precedes(SessionMediaRecord media) =>
        media.EventSequence < EventSequence || (media.EventSequence == EventSequence && media.Id.CompareTo(Id) > 0);
}
