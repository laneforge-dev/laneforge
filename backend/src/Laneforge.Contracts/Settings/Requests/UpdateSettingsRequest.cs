using Laneforge.Contracts.Settings.Models;

namespace Laneforge.Contracts.Settings.Requests;

public sealed record UpdateSettingsRequest(
    string DefaultMode,
    string? PreferredAgent = null,
    bool? ConciseResponses = null,
    bool? CompactCommandOutput = null,
    string? Editor = null,
    bool? DiscoverSessions = null,
    IReadOnlyList<AgentPathContract>? Agents = null);
