using BenchmarkDotNet.Attributes;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;
using Laneforge.Git.Overlaps;
using Old = Laneforge.Benchmarks.Git.Baseline;

namespace Laneforge.Benchmarks.Git;

public class OverlapDetectorBenchmarks : BenchmarkBase
{
    private const int Lanes = 30;
    private const int FilesPerLane = 50;
    private const int SharedPaths = 80;

    private IReadOnlyList<Old.Lane> _baselineLanes = null!;
    private IReadOnlyList<RadarLaneChanges> _lanes = null!;

    [GlobalSetup]
    public void Setup()
    {
        List<Old.Lane> baseline = [];
        List<RadarLaneChanges> lanes = [];
        for (var lane = 0; lane < Lanes; lane++)
        {
            List<Old.ChangedFile> oldFiles = [];
            Dictionary<string, Old.GitFileDiff> oldDiffs = new(StringComparer.Ordinal);
            List<RadarChangedFile> files = [];
            Dictionary<string, GitFileDiff> diffs = new(StringComparer.Ordinal);
            for (var file = 0; file < FilesPerLane; file++)
            {
                var path = $"src/shared-{(lane * 7 + file * 3) % SharedPaths}.cs";
                if (diffs.ContainsKey(path))
                {
                    continue;
                }

                var start = (lane * 13 + file * 17) % 400 + 1;
                oldFiles.Add(new Old.ChangedFile(path, Old.FileChangeKind.Modified, true, false));
                oldDiffs[path] = new Old.GitFileDiff(path, 3, 1, [new Old.GitLineRange(start, start + 2)], false);
                files.Add(new RadarChangedFile(path, GitChangeKind.Modified, true, false, 3, 1));
                diffs[path] = new GitFileDiff(path, 3, 1, [new GitLineRange(start, start + 2, false)], false);
            }

            baseline.Add(new Old.Lane($"lane-{lane}", $"feature-{lane}", oldFiles, oldDiffs));
            lanes.Add(new RadarLaneChanges($"lane-{lane}", $"feature-{lane}", "head", "base", new GitDivergence(0, 1), false, files, diffs));
        }

        _baselineLanes = baseline;
        _lanes = lanes;
    }

    [Benchmark(Baseline = true)]
    public int Baseline() => Old.OverlapDetector.Detect(_baselineLanes).Count;

    [Benchmark]
    public int Detector() => OverlapDetector.Detect(_lanes).Count;
}
