using Laneforge.Agents.Models.UsageLimits;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static UsageLimitWindowContract Map(UsageLimitWindow window) =>
        new(window.Id, Map(window.Kind), window.Label, window.Scope, window.UsedPercent, window.ResetsAt, window.WindowMinutes);
}
