using System.Globalization;
using BenchmarkDotNet.Attributes;
using Laneforge.Core.Git.Models;
using Laneforge.Core.Radar;
using Laneforge.Core.Radar.Models;

namespace Laneforge.Benchmarks.Baseline.Git;

[Scenario("OverlapDetector.Detect")]
public class OverlapDetectorBenchmarks : BenchmarkBase
{
    private IReadOnlyList<Lane> _lanes = [];

    [GlobalSetup]
    public void Setup()
    {
        Dictionary<int, List<ChangedFile>> files = [];
        Dictionary<int, Dictionary<string, GitFileDiff>> diffs = [];
        foreach (var line in BenchmarkFixtures.Text("radar/overlap-30-lanes.tsv").Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1))
        {
            var cells = line.Split('\t');
            var lane = int.Parse(cells[0], CultureInfo.InvariantCulture);
            var start = int.Parse(cells[2], CultureInfo.InvariantCulture);
            if (!files.TryGetValue(lane, out var laneFiles))
            {
                laneFiles = [];
                files[lane] = laneFiles;
                diffs[lane] = new Dictionary<string, GitFileDiff>(StringComparer.Ordinal);
            }

            laneFiles.Add(new ChangedFile(cells[1], FileChangeKind.Modified, true, false, 3, 1));
            diffs[lane][cells[1]] = new GitFileDiff(cells[1], 3, 1, [new GitLineRange(start, start + 2)], false);
        }

        _lanes = [.. files.Keys.Order().Select(lane =>
            new Lane($"lane-{lane}", $"feature-{lane}", LaneKind.Branch, $"feature-{lane}", null, false, "head", 1, 0, false, files[lane], null) { Diffs = diffs[lane] })];
    }

    [Benchmark]
    public int Detect() => OverlapDetector.Detect(_lanes).Count;
}
