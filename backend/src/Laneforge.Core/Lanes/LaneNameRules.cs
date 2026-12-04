using System.Text.RegularExpressions;

namespace Laneforge.Core.Lanes;

internal static partial class LaneNameRules
{
    public static bool IsValid(string? name) => name is not null && LaneNamePattern().IsMatch(name);

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,63}$", RegexOptions.CultureInvariant)]
    private static partial Regex LaneNamePattern();
}
