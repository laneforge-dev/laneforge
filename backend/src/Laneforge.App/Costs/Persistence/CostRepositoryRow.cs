using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal sealed record CostRepositoryRow(string Id, string Name, bool Removed)
{
    public static CostRepositoryRow Read(ref StoreRowReader row) => new(row.Get<string>(0), row.Get<string>(1), row.Get<bool>(2));
}
