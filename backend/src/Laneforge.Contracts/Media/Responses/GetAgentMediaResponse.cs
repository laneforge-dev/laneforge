using Laneforge.Contracts.Media.Models;

namespace Laneforge.Contracts.Media.Responses;

public sealed record GetAgentMediaResponse(IReadOnlyList<AgentMediaContract> Items, string? NextCursor, int Total);
