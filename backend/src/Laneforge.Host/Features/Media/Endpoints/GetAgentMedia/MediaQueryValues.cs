using Laneforge.Contracts.Features.Media.Models;

namespace Laneforge.Host.Features.Media.Endpoints.GetAgentMedia;

internal static class MediaQueryValues
{
    public static bool TryParseKind(string? value, out AgentMediaKindContract? kind)
    {
        kind = null;
        if (string.IsNullOrEmpty(value))
        {
            return true;
        }

        if (!TryParse<AgentMediaKindContract>(value, out var parsed))
        {
            return false;
        }

        kind = parsed;
        return true;
    }

    public static bool TryParseSources(IReadOnlyList<string> values, out IReadOnlyList<AgentMediaSourceContract> sources)
    {
        List<AgentMediaSourceContract> parsed = [];
        sources = parsed;
        foreach (var value in values)
        {
            if (!TryParse<AgentMediaSourceContract>(value, out var source))
            {
                return false;
            }

            parsed.Add(source);
        }

        return true;
    }

    private static bool TryParse<TEnum>(string value, out TEnum parsed)
        where TEnum : struct, Enum =>
        Enum.TryParse(value, ignoreCase: true, out parsed)
        && Enum.IsDefined(parsed)
        && !value.Any(char.IsAsciiDigit);
}
