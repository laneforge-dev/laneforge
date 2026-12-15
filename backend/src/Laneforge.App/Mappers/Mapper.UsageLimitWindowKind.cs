using Laneforge.Agents.Models.UsageLimits;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static UsageLimitWindowKindContract Map(UsageLimitWindowKind kind) =>
        Enum.TryParse<UsageLimitWindowKindContract>(kind.ToString(), out var mapped) ? mapped : UsageLimitWindowKindContract.Other;
}
