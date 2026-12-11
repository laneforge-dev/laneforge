using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Settings.Models;

public sealed record SettingsContract(
    string DefaultMode,
    string? ClaudePath,
    string? CodexPath,
    AgentVendorContract PreferredVendor = AgentVendorContract.ClaudeCode,
    bool ConciseResponses = false,
    bool CompactCommandOutput = false,
    string? Editor = null,
    bool DiscoverSessions = false);
