using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Settings;

internal sealed record GeneralSettings(
    string PreferredAgent,
    string DefaultMode,
    bool ConciseResponses,
    bool CompactCommandOutput,
    bool DiscoverSessions,
    string Editor = "")
{
    public static GeneralSettings Default { get; } = new("claude-code", AgentModes.Default, false, false, false);
}
