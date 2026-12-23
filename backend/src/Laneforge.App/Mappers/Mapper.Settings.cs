using Laneforge.App.Settings.Models;
using Laneforge.Contracts.Settings.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static SettingsContract Map(
        GeneralSettings general,
        IReadOnlyList<AgentPathContract> agentPaths,
        IReadOnlyList<AgentModelDefaultContract> agentModels,
        AgentModelChoiceContract? lastUsed) =>
        new(
            general.DefaultMode,
            general.Editor,
            general.DiscoverSessions,
            agentPaths,
            agentModels,
            lastUsed);
}
