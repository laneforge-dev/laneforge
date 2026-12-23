using Laneforge.Contracts.Costs.Responses;
using Mediator;

namespace Laneforge.App.Costs.LaneTokens;

public sealed record GetLaneTokensQuery(DateTimeOffset? From, DateTimeOffset? To, string? Agent, Guid? RepositoryId = null) : IQuery<GetLaneTokensResponse>;
