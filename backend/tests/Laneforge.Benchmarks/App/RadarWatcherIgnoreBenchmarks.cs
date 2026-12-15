using BenchmarkDotNet.Attributes;
using Laneforge.App.Workspaces.Radar;

namespace Laneforge.Benchmarks.App;

public class RadarWatcherIgnoreBenchmarks : BenchmarkBase
{
    private const int PathCount = 10_000;
    private const string Root = "/Users/dev/worktrees/lane";

    private static readonly string[] OldIgnoredSegments =
    [
        $"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}objects",
        $"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}logs"
    ];

    private static readonly string[] Shapes =
    [
        "src/Feature/Handlers/CreateThingHandler.cs",
        ".git/objects/ab/cdef0123456789",
        ".git/index",
        "web/node_modules/react/cjs/react.development.js",
        "src/App/bin/Debug/net10.0/App.dll",
        "src/App/obj/project.assets.json",
        "docs/guide/getting-started.md",
        ".git/logs/refs/heads/main"
    ];

    private string[] _fullPaths = [];
    private string[] _relativePaths = [];

    [GlobalSetup]
    public void Setup()
    {
        _fullPaths = new string[PathCount];
        _relativePaths = new string[PathCount];
        for (var index = 0; index < PathCount; index++)
        {
            _relativePaths[index] = Shapes[index % Shapes.Length];
            _fullPaths[index] = $"{Root}/{_relativePaths[index]}";
        }
    }

    [Benchmark(Baseline = true)]
    public int OldContainsFilter()
    {
        var ignored = 0;
        foreach (var path in _fullPaths)
        {
            if (OldIgnoredSegments.Any(segment => path.Contains(segment, StringComparison.Ordinal)))
            {
                ignored++;
            }
        }

        return ignored;
    }

    [Benchmark]
    public int SpanSegmentFilter()
    {
        var ignored = 0;
        foreach (var path in _fullPaths)
        {
            if (RadarWatcher.IsIgnored(path.AsSpan(Root.Length + 1)))
            {
                ignored++;
            }
        }

        return ignored;
    }
}
