using System.Globalization;

namespace Laneforge.Core.Media.Models;

internal sealed record MediaCursor(long EventSequence, Guid Id)
{
    private const char Separator = '_';

    public static MediaCursor From(SessionMedia media) => new(media.EventSequence, media.Id);

    public static bool TryParse(string? value, out MediaCursor cursor)
    {
        cursor = new MediaCursor(0, Guid.Empty);
        var parts = value?.Split(Separator);
        if (parts is not [var sequence, var id]
            || !long.TryParse(sequence, NumberStyles.None, CultureInfo.InvariantCulture, out var eventSequence)
            || !Guid.TryParseExact(id, "N", out var mediaId))
        {
            return false;
        }

        cursor = new MediaCursor(eventSequence, mediaId);
        return true;
    }

    public string Format() => string.Create(CultureInfo.InvariantCulture, $"{EventSequence}{Separator}{Id:N}");

    public bool Precedes(SessionMedia media) =>
        media.EventSequence < EventSequence || (media.EventSequence == EventSequence && media.Id.CompareTo(Id) > 0);
}
