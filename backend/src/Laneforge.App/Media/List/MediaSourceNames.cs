using Laneforge.Agents.Models.Events;
using Laneforge.App.Media.Mapping;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media.List;

internal static class MediaSourceNames
{
    public static bool TryParse(IReadOnlyList<string> values, out AgentMediaSources sources)
    {
        sources = AgentMediaSources.None;
        foreach (var value in values)
        {
            if (!TryParse(value, out var source))
            {
                return false;
            }

            sources |= MediaMapper.ToSources(source);
        }

        return true;
    }

    private static bool TryParse(string value, out AgentMediaSourceContract source)
    {
        foreach (var candidate in Enum.GetValues<AgentMediaSourceContract>())
        {
            if (string.Equals(candidate.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                source = candidate;
                return true;
            }
        }

        source = default;
        return false;
    }
}
