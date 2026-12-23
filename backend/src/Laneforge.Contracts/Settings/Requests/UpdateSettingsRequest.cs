using Laneforge.Contracts.Settings.Models;

namespace Laneforge.Contracts.Settings.Requests;

public sealed record UpdateSettingsRequest(
    string? DefaultMode = null,
    string? Editor = null,
    bool? DiscoverSessions = null,
    IReadOnlyList<AgentPathContract>? Agents = null,
    IReadOnlyList<AgentModelDefaultContract>? AgentModels = null);
