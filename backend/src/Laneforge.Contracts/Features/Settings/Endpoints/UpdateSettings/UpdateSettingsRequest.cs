using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Settings.Endpoints.UpdateSettings;

public sealed record UpdateSettingsRequest(
    string DefaultMode,
    string? ClaudePath,
    string? CodexPath,
    AgentVendorContract? PreferredVendor = null,
    bool? ConciseResponses = null,
    bool? CompactCommandOutput = null,
    string? Editor = null,
    bool? DiscoverSessions = null);
