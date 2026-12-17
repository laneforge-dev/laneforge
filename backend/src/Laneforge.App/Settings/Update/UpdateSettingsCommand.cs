using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Settings.Update;

public sealed record UpdateSettingsCommand(
    string DefaultMode,
    string? PreferredAgent,
    bool? ConciseResponses,
    bool? CompactCommandOutput,
    string? Editor,
    bool? DiscoverSessions,
    IReadOnlyList<AgentPathContract>? Agents) : ICommand<SettingsContract>;
