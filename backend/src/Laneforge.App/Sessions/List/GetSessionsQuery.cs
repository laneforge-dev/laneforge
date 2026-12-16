using Laneforge.Contracts.Sessions.Responses;
using Mediator;

namespace Laneforge.App.Sessions.List;

public sealed record GetSessionsQuery(Guid? LaneId, bool IncludeArchived, string? After, int Take) : IQuery<GetSessionsResponse>
{
    public const int DefaultTake = 100;
    public const int MaximumTake = 500;
}
