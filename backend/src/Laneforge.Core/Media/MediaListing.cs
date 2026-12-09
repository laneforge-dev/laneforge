using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Media;

internal static class MediaListing
{
    public static MediaPage Page(IEnumerable<SessionMedia> media, MediaQuery query)
    {
        List<SessionMedia> ordered =
        [
            .. media
                .Where(item => Matches(item, query))
                .OrderByDescending(item => item.EventSequence)
                .ThenBy(item => item.Id)
        ];
        var limit = Math.Max(1, query.Limit);
        var around = query.Around is { } aroundId ? ordered.FindIndex(item => item.Id == aroundId) : -1;
        var start = around >= 0 ? 0 : Start(ordered, query);
        List<SessionMedia> items = [.. ordered.Skip(start).Take(Math.Max(limit, around + 1))];
        var nextCursor = items.Count > 0 && start + items.Count < ordered.Count
            ? MediaCursor.From(items[^1]).Format()
            : null;
        return new MediaPage(items, nextCursor, ordered.Count);
    }

    private static int Start(List<SessionMedia> ordered, MediaQuery query)
    {
        if (MediaCursor.TryParse(query.Before, out var cursor))
        {
            var after = ordered.FindIndex(cursor.Precedes);
            return after < 0 ? ordered.Count : after;
        }

        return 0;
    }

    private static bool Matches(SessionMedia media, MediaQuery query)
    {
        if (query.Kind is { } kind && media.Kind != kind)
        {
            return false;
        }

        if (query.Sources != MediaSources.None && (media.Sources & query.Sources) == MediaSources.None)
        {
            return false;
        }

        var search = query.Search?.Trim();
        return string.IsNullOrEmpty(search)
               || media.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
               || media.Path?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;
    }
}
