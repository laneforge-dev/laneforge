using Laneforge.App.Costs.Persistence;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Costs.Responses;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static LaneTokensContract Map(LaneTokensRow row) =>
        new(row.LaneId, row.RepositoryId, row.RepositoryName, row.LaneName, row.Branch, row.Kind, row.Removed, row.AgentId, row.Tokens, row.CostUsd, row.CostEstimated);

    public static GetLaneTokensResponse Map(IReadOnlyList<LaneTokensRow> rows, DateTimeOffset from, DateTimeOffset to)
    {
        var lanes = new LaneTokensContract[rows.Count];
        long total = 0;
        for (var index = 0; index < rows.Count; index++)
        {
            lanes[index] = Map(rows[index]);
            total += rows[index].Tokens;
        }

        return new GetLaneTokensResponse(from, to, total, lanes);
    }
}
