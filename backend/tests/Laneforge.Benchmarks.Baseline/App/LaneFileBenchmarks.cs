using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Abstraction.Git;
using Laneforge.Host.Features.Radar.Options;
using Laneforge.Host.Features.Radar.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("LaneContentReader.ReadWorktreeFileAsync (File.ReadAllTextAsync) / ReadFileAtCommitAsync with an empty LaneContentCache, then LaneFileContent.Classify")]
public class LaneFileBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;
    private LaneFileLayout _layout = null!;
    private IGitRepositoryReader _git = null!;

    [Params(LaneFileLayout.Text10KB, LaneFileLayout.Text3MB, LaneFileLayout.Binary50MB)]
    public string File { get; set; } = "";

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        _git = _host.Services.GetRequiredService<IGitRepositoryReader>();
        _layout = LaneFileLayout.Create();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _layout.Delete();
        _host.Dispose();
    }

    [Benchmark]
    public async Task<bool> Worktree()
    {
        var modified = await NewReader().ReadWorktreeFileAsync(_layout.Root, LaneFileLayout.PathOf(File), CancellationToken.None);
        return LaneFileContent.Classify(null, modified).IsBinary;
    }

    [Benchmark]
    public async Task<bool> Revision()
    {
        var modified = await NewReader().ReadFileAtCommitAsync(_layout.Root, _layout.Commit, LaneFileLayout.PathOf(File), CancellationToken.None);
        return LaneFileContent.Classify(null, modified).IsBinary;
    }

    private LaneContentReader NewReader() => new(_git, new LaneContentCache(Options.Create(new RadarOptions())));
}
