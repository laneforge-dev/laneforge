using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Contracts.Settings.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static SettingsContract Map(GeneralSettings general, PreferredAgentChoice choice, IReadOnlyList<AgentPathContract> agentPaths) =>
        new(
            general.DefaultMode,
            choice.Agent.Value,
            choice.MissingAgentId,
            general.ConciseResponses,
            general.CompactCommandOutput,
            general.Editor,
            general.DiscoverSessions,
            agentPaths);
}
