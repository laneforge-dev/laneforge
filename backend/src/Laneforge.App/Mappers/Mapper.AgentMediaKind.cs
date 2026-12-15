using Laneforge.Agents.Models.Events;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentMediaKindContract Map(AgentMediaKind kind) =>
        kind == AgentMediaKind.Image ? AgentMediaKindContract.Image : AgentMediaKindContract.File;
}
