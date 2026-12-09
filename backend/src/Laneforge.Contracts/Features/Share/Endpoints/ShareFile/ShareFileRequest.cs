using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

public sealed record ShareFileRequest(
    AgentVendorContract Vendor,
    string Path,
    string? Caption,
    string? Cwd,
    string? ToolUseId,
    string? ThreadId,
    string? EnvironmentSessionId,
    int? ParentProcessId);
