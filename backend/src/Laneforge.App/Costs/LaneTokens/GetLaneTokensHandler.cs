using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Persistence;
using Laneforge.Contracts.Costs.Responses;
using Mediator;

namespace Laneforge.App.Costs.LaneTokens;

internal sealed class GetLaneTokensHandler(IStoreSqlReader sql, TimeProvider timeProvider) : IQueryHandler<GetLaneTokensQuery, GetLaneTokensResponse>
{
    public async ValueTask<GetLaneTokensResponse> Handle(GetLaneTokensQuery query, CancellationToken cancellationToken)
    {
        var to = query.To ?? timeProvider.GetUtcNow();
        var from = query.From ?? to;
        var rows = await sql.QueryAsync(
            LaneTokensSql.ByLane,
            [new StoreParameter("@from", from), new StoreParameter("@to", to), new StoreParameter("@agent_id", query.Agent), new StoreParameter("@repository_id", query.RepositoryId)],
            LaneTokensRow.Read,
            cancellationToken);
        return Mapper.Map(rows, from, to);
    }
}
