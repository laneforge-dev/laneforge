using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Settings.Models;

internal sealed record GeneralSettings
{
    public string DefaultMode { get; init; } = AgentModes.AcceptEdits;
    public string? PreferredAgent { get; init; }
    public bool ConciseResponses { get; init; }
    public bool CompactCommandOutput { get; init; }
    public string? Editor { get; init; }
    public bool DiscoverSessions { get; init; }
}
