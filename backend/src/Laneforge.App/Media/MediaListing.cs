using Laneforge.Agents.Models.Events;
using Laneforge.App.Media.Models;

namespace Laneforge.App.Media;

internal static class MediaListing
{
    public static MediaPage Page(IEnumerable<SessionMediaRecord> media, MediaQuery query)
    {
        List<SessionMediaRecord> ordered =
        [
            .. media
                .Where(item => Matches(item, query))
                .OrderByDescending(item => item.EventSequence)
                .ThenBy(item => item.Id)
        ];
        var limit = Math.Max(1, query.Limit);
        var around = query.Around is { } aroundId ? ordered.FindIndex(item => item.Id == aroundId) : -1;
        var start = around >= 0 ? 0 : Start(ordered, query);
        List<SessionMediaRecord> items = [.. ordered.Skip(start).Take(Math.Max(limit, around + 1))];
        var nextCursor = items.Count > 0 && start + items.Count < ordered.Count
            ? MediaCursor.From(items[^1]).Format()
            : null;
        return new MediaPage(items, nextCursor, ordered.Count);
    }

    private static int Start(List<SessionMediaRecord> ordered, MediaQuery query)
    {
        if (MediaCursor.TryParse(query.Before, out var cursor))
        {
            var after = ordered.FindIndex(cursor.Precedes);
            return after < 0 ? ordered.Count : after;
        }

        return 0;
    }

    private static bool Matches(SessionMediaRecord media, MediaQuery query)
    {
        if (query.Kind is { } kind && media.Kind != kind)
        {
            return false;
        }

        if (query.Sources != AgentMediaSources.None && ((AgentMediaSources)media.Sources & query.Sources) == AgentMediaSources.None)
        {
            return false;
        }

        var search = query.Search?.Trim();
        return string.IsNullOrEmpty(search)
               || media.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
               || media.Path?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;
    }
}
