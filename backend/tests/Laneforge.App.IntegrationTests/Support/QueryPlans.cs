using Laneforge.App.Persistence.Connections;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SQLite.Framework;

namespace Laneforge.App.IntegrationTests.Support;

internal static class QueryPlans
{
    private const int DetailColumn = 3;

    public static IReadOnlyList<string> Explain(this AppHarness harness, string sql, params SQLiteParameter[] parameters)
    {
        var pool = harness.Services.GetRequiredService<LaneforgeConnectionPool>();
        var connection = pool.Rent();
        try
        {
            var details = new List<string>();
            using var reader = connection.CreateCommand("EXPLAIN QUERY PLAN " + sql, [.. parameters]).ExecuteReader();
            while (reader.Read())
            {
                details.Add(reader.GetString(DetailColumn)!);
            }

            return details;
        }
        finally
        {
            pool.Return(connection);
        }
    }
}
