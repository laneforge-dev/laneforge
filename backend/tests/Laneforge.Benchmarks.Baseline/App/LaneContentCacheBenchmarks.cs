using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Abstraction.Git;
using Laneforge.Host.Features.Radar.Options;
using Laneforge.Host.Features.Radar.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("LaneContentCache.InvalidatePath(path, includeChildren: true) per delete event (RadarRepositoryWatch), then LaneContentReader.ReadWorktreeFileAsync of a cached file")]
public class LaneContentCacheBenchmarks : BenchmarkBase
{
    private const int CachedFiles = 1_000;
    private const int DeleteEvents = 10_000;

    private OldHost _host = null!;
    private string _root = "";
    private LaneContentCache _cache = null!;
    private LaneContentReader _reader = null!;
    private string[] _deleted = [];

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        _root = Path.Combine(Path.GetTempPath(), "laneforge-lane-cache-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "src"));
        _cache = new LaneContentCache(Options.Create(new RadarOptions()));
        _reader = new LaneContentReader(_host.Services.GetRequiredService<IGitRepositoryReader>(), _cache);
        for (var index = 0; index < CachedFiles; index++)
        {
            var relative = Path.Combine("src", $"file-{index}.cs");
            System.IO.File.WriteAllText(Path.Combine(_root, relative), $"// file {index}\n");
            _reader.ReadWorktreeFileAsync(_root, relative, CancellationToken.None).GetAwaiter().GetResult();
        }

        _deleted = [.. Enumerable.Range(0, DeleteEvents).Select(index => Path.Combine(_root, "bin", "obj", $"output-{index}.o"))];
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        Directory.Delete(_root, true);
        _host.Dispose();
    }

    [Benchmark]
    public async Task<bool> BuildBurstThenRead()
    {
        foreach (var path in _deleted)
        {
            _cache.InvalidatePath(path, includeChildren: true);
        }

        var content = await _reader.ReadWorktreeFileAsync(_root, Path.Combine("src", "file-0.cs"), CancellationToken.None);
        return content is not null;
    }
}
