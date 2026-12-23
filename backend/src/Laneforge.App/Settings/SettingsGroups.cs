using Laneforge.App.Settings.Models;
using Laneforge.Common.Settings;

namespace Laneforge.App.Settings;

internal static class SettingsGroups
{
    public const string General = "general";
    public const string Agents = "agents";
    public const string LastUsed = "last-used";

    public static IServiceCollection AddSettingsGroups(this IServiceCollection services) =>
        services
            .AddSettingsGroup(General, SettingsJsonContext.Default.GeneralSettings, static () => new GeneralSettings())
            .AddSettingsGroup(Agents, SettingsJsonContext.Default.AgentsSettings, static () => new AgentsSettings())
            .AddSettingsGroup(LastUsed, SettingsJsonContext.Default.LastUsedAgentSettings, static () => new LastUsedAgentSettings());
}
