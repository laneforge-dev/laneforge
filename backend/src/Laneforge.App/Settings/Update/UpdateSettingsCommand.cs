using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Settings.Update;

public sealed record UpdateSettingsCommand(
    string? DefaultMode,
    string? Editor,
    bool? DiscoverSessions,
    IReadOnlyList<AgentPathContract>? Agents,
    IReadOnlyList<AgentModelDefaultContract>? AgentModels = null) : ICommand<SettingsContract>;
