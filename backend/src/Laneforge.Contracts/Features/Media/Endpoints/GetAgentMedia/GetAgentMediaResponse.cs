using Laneforge.Contracts.Features.Media.Models;

namespace Laneforge.Contracts.Features.Media.Endpoints.GetAgentMedia;

public sealed record GetAgentMediaResponse(IReadOnlyList<AgentMediaContract> Items, string? NextCursor, int Total);
