using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal static class CostUnpricedModelRow
{
    public static string Read(ref StoreRowReader row) => row.Get<string>(0);
}
