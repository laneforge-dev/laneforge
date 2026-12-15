using System.Globalization;

namespace Laneforge.Benchmarks.Baseline.Costs;

internal sealed record CostHistoryRow(int Session, int MinutesAgo, string Model, int Input, int CacheRead, int Output, double CostUsd, bool Tool, bool ToolError)
{
    public const string Fixture = "costs/cost-history.tsv";

    public static IReadOnlyList<CostHistoryRow> ReadAll()
    {
        List<CostHistoryRow> rows = [];
        foreach (var line in BenchmarkFixtures.Text(Fixture).Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1))
        {
            var cells = line.Split('\t');
            rows.Add(new CostHistoryRow(
                Int(cells[0]),
                Int(cells[1]),
                cells[2],
                Int(cells[3]),
                Int(cells[4]),
                Int(cells[5]),
                double.Parse(cells[6], CultureInfo.InvariantCulture),
                cells[7] == "1",
                cells[8] == "1"));
        }

        return rows;
    }

    private static int Int(string text) => int.Parse(text, CultureInfo.InvariantCulture);
}
