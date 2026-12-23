using Laneforge.Contracts.Costs.Models;

namespace Laneforge.Contracts.Costs.Responses;

public sealed record GetLaneTokensResponse(DateTimeOffset From, DateTimeOffset To, long TotalTokens, IReadOnlyList<LaneTokensContract> Lanes);
