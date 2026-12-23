using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Targets;

internal sealed class TargetTable
{
    public const string AnyCase = "*";

    private readonly IReadOnlyList<TargetRow> _rows;

    private TargetTable(IReadOnlyList<TargetRow> rows) => _rows = rows;

    public IReadOnlyList<TargetRow> Rows => _rows;

    public static TargetTable Parse(string markdown)
    {
        List<TargetRow> rows = [];
        foreach (var rawLine in markdown.Split('\n'))
        {
            var line = rawLine.Trim();
            if (!line.StartsWith('|'))
            {
                continue;
            }

            var cells = line.Trim('|').Split('|').Select(cell => cell.Trim()).ToArray();
            if (cells.Length < 4 || cells[0] == "Scenario" || cells[0].StartsWith("---", StringComparison.Ordinal))
            {
                continue;
            }

            rows.Add(new TargetRow(cells[0], cells[1].Trim('`'), Duration.Parse(cells[2]), cells[3]));
        }

        return new TargetTable(rows);
    }

    public TargetRow? Find(ScenarioKey key)
    {
        var scenarioRows = _rows.Where(row => string.Equals(row.Scenario, key.Class, StringComparison.Ordinal)).ToArray();
        foreach (var candidate in CaseCandidates(key))
        {
            var row = scenarioRows.FirstOrDefault(target => string.Equals(target.Case, candidate, StringComparison.Ordinal));
            if (row is not null)
            {
                return row;
            }
        }

        return null;
    }

    public TargetRow Require(ScenarioKey key) => Find(key) ?? throw new ReportException($"no target for {key}");

    private static IEnumerable<string> CaseCandidates(ScenarioKey key)
    {
        yield return key.Case;
        if (key.Parameters.Length > 0)
        {
            yield return key.Method;
            yield return key.Parameters;
            foreach (var assignment in key.Parameters.Split('&'))
            {
                var equals = assignment.IndexOf('=', StringComparison.Ordinal);
                if (equals >= 0)
                {
                    yield return assignment[(equals + 1)..];
                }
            }
        }

        yield return AnyCase;
    }
}
