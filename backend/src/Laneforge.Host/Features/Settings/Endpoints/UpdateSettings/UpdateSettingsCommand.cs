using Laneforge.Contracts.Features.Settings.Models;

namespace Laneforge.Host.Features.Settings.Endpoints.UpdateSettings;

internal sealed record UpdateSettingsCommand(
    string DefaultMode,
    string? ClaudePath,
    string? CodexPath,
    AgentVendorContract? PreferredVendor,
    bool? ConciseResponses,
    bool? CompactCommandOutput,
    string? Editor,
    bool? DiscoverSessions = null) : ICommand<SettingsContract>;
