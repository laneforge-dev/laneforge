using System.Globalization;
using BenchmarkDotNet.Attributes;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;
using Laneforge.Git.Overlaps;

namespace Laneforge.Benchmarks.Git;

[Scenario(
    "Overlap detector",
    "OverlapDetector.Detect",
    84,
    "69/84-g-git-module",
    "30 lanes with up to 50 changed files each over 80 shared paths, one 3-line hunk per file (`radar/overlap-30-lanes.tsv`)")]
public class OverlapDetectorBenchmarks : BenchmarkBase
{
    private IReadOnlyList<RadarLaneChanges> _lanes = [];

    [GlobalSetup]
    public void Setup()
    {
        Dictionary<int, List<RadarChangedFile>> files = [];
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

            laneFiles.Add(new RadarChangedFile(cells[1], GitChangeKind.Modified, true, false, 3, 1));
            diffs[lane][cells[1]] = new GitFileDiff(cells[1], 3, 1, [new GitLineRange(start, start + 2, false)], false);
        }

        _lanes = [.. files.Keys.Order().Select(lane =>
            new RadarLaneChanges($"lane-{lane}", $"feature-{lane}", "head", "base", new GitDivergence(0, 1), false, files[lane], diffs[lane]))];
    }

    [Benchmark]
    public int Detect() => OverlapDetector.Detect(_lanes).Count;
}
