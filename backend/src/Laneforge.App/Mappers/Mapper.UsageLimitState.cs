using Laneforge.Agents.Models.UsageLimits;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static UsageLimitStateContract Map(UsageLimitState state) =>
        Enum.TryParse<UsageLimitStateContract>(state.ToString(), out var mapped) ? mapped : UsageLimitStateContract.Unavailable;
}
