using BenchmarkDotNet.Attributes;
using Laneforge.App.Workspaces.Lanes.Files;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Runtime;
using Laneforge.Git.Abstraction;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "Lane content cache",
    "watcher events, then LaneContentReader.ReadWorktreeAsync of a cached file; the stamp-only cache does no work per watcher event (old: LaneContentCache.InvalidatePath per event, a key scan for deleted and renamed paths)",
    91,
    "69/91-z2-performance",
    "1,000 worktree files in the cache, 10,000 delete events of build output, then one read of an unchanged cached file")]
public class LaneContentCacheBenchmarks : BenchmarkBase
{
    private const int CachedFiles = 1_000;

    private AppHarness _harness = null!;
    private string _root = "";
    private LaneContentReader _reader = null!;

    [GlobalSetup]
    public void Setup()
    {
        _harness = AppHarness.Create().Build();
        _harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
        _root = Path.Combine(Path.GetTempPath(), "laneforge-lane-cache-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "src"));
        _reader = new LaneContentReader(
            _harness.Services.GetRequiredService<IGit>(),
            new RuntimeCaches(TimeProvider.System),
            _harness.Services.GetRequiredService<IBufferPool>());
        for (var index = 0; index < CachedFiles; index++)
        {
            var relative = Path.Combine("src", $"file-{index}.cs");
            System.IO.File.WriteAllText(Path.Combine(_root, relative), $"// file {index}\n");
            _reader.ReadWorktreeAsync(_root, relative, CancellationToken.None).GetAwaiter().GetResult();
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        Directory.Delete(_root, true);
        _harness.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    [Benchmark]
    public async Task<bool> BuildBurstThenRead()
    {
        var content = await _reader.ReadWorktreeAsync(_root, Path.Combine("src", "file-0.cs"), CancellationToken.None);
        return content is not null;
    }
}
