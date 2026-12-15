namespace Laneforge.Contracts.Settings.Models;

public sealed record SettingsContract(
    string DefaultMode,
    string PreferredAgent,
    string? MissingPreferredAgent,
    bool ConciseResponses,
    bool CompactCommandOutput,
    string? Editor,
    bool DiscoverSessions,
    IReadOnlyList<AgentPathContract> Agents);
