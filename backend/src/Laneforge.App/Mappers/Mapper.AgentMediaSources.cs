using Laneforge.Agents.Models.Events;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentMediaSources Map(AgentMediaSourceContract source) => source switch
    {
        AgentMediaSourceContract.Tool => AgentMediaSources.Tool,
        AgentMediaSourceContract.Generated => AgentMediaSources.Generated,
        AgentMediaSourceContract.Written => AgentMediaSources.Written,
        AgentMediaSourceContract.Mentioned => AgentMediaSources.Mentioned,
        AgentMediaSourceContract.Sent => AgentMediaSources.Sent,
        _ => AgentMediaSources.None
    };
}
