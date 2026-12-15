using Laneforge.Agents.Models.Events;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static IReadOnlyList<AgentMediaSourceContract> Map(AgentMediaSources sources)
    {
        if (sources == AgentMediaSources.None)
        {
            return [];
        }

        var result = new List<AgentMediaSourceContract>(5);
        AddSource(result, sources, AgentMediaSources.Tool, AgentMediaSourceContract.Tool);
        AddSource(result, sources, AgentMediaSources.Generated, AgentMediaSourceContract.Generated);
        AddSource(result, sources, AgentMediaSources.Written, AgentMediaSourceContract.Written);
        AddSource(result, sources, AgentMediaSources.Mentioned, AgentMediaSourceContract.Mentioned);
        AddSource(result, sources, AgentMediaSources.Sent, AgentMediaSourceContract.Sent);
        return result;
    }

    private static void AddSource(List<AgentMediaSourceContract> result, AgentMediaSources sources, AgentMediaSources flag, AgentMediaSourceContract contract)
    {
        if ((sources & flag) != 0)
        {
            result.Add(contract);
        }
    }
}
