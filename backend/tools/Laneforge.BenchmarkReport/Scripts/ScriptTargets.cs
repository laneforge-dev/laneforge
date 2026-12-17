using System.Globalization;
using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Scripts;

internal sealed class ScriptTargets
{
    private const int ColumnCount = 3;

    private readonly Dictionary<string, ScriptTarget> _targets = new(StringComparer.Ordinal);

    public static ScriptTargets Parse(string markdown)
    {
        var targets = new ScriptTargets();
        foreach (var rawLine in markdown.Split('\n'))
        {
            var line = rawLine.Trim();
            if (!line.StartsWith("| `", StringComparison.Ordinal))
            {
                continue;
            }

            var cells = line.Trim('|').Split('|').Select(cell => cell.Trim()).ToArray();
            if (cells.Length != ColumnCount)
            {
                continue;
            }

            var name = cells[0].Trim('`');
            var (value, unit) = ScriptValue.Parse(cells[1]);
            targets._targets[name] = new ScriptTarget(name, value, unit, cells[2]);
        }

        return targets;
    }

    public ScriptTarget Require(ScriptCase measured)
    {
        if (!_targets.TryGetValue(measured.Name, out var target))
        {
            throw new ReportException($"no target for {measured.Name}");
        }

        return target.Unit == measured.Unit
            ? target
            : throw new ReportException(string.Create(CultureInfo.InvariantCulture, $"{measured.Name} is measured in {measured.Unit}, its target in {target.Unit}"));
    }
}
