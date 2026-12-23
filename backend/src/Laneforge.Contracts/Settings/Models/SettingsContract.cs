namespace Laneforge.Contracts.Settings.Models;

public sealed record SettingsContract(
    string DefaultMode,
    string? Editor,
    bool DiscoverSessions,
    IReadOnlyList<AgentPathContract> Agents,
    IReadOnlyList<AgentModelDefaultContract>? AgentModels = null,
    AgentModelChoiceContract? LastUsed = null);
