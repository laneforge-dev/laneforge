using BenchmarkDotNet.Attributes;
using Laneforge.App.Workspaces.Lanes.Files;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Runtime;
using Laneforge.Git.Abstraction;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "Lane file",
    "LaneContentReader.ReadWorktreeAsync / ReadCommitAsync with an empty cache, then LaneFileContent.Classify (old: LaneContentReader.ReadWorktreeFileAsync / ReadFileAtCommitAsync, then LaneFileContent.Classify)",
    91,
    "69/91-z2-performance",
    "one file of a real git repository read cold from the worktree and from the commit: 10 KB text, 3 MB text (over the 2 MiB limit), 50 MB binary")]
public class LaneFileBenchmarks : BenchmarkBase
{
    private AppHarness _harness = null!;
    private LaneFileLayout _layout = null!;
    private IGit _git = null!;
    private IBufferPool _buffers = null!;

    [Params(LaneFileLayout.Text10KB, LaneFileLayout.Text3MB, LaneFileLayout.Binary50MB)]
    public string File { get; set; } = "";

    [GlobalSetup]
    public void Setup()
    {
        _harness = AppHarness.Create().WithRealGit().Build();
        _harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
        _git = _harness.Services.GetRequiredService<IGit>();
        _buffers = _harness.Services.GetRequiredService<IBufferPool>();
        _layout = LaneFileLayout.Create();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _layout.Delete();
        _harness.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    [Benchmark]
    public async Task<bool> Worktree()
    {
        var modified = await NewReader().ReadWorktreeAsync(_layout.Root, LaneFileLayout.PathOf(File), CancellationToken.None);
        return LaneFileContent.Classify(null, modified).IsBinary;
    }

    [Benchmark]
    public async Task<bool> Revision()
    {
        var modified = await NewReader().ReadCommitAsync(_layout.Root, _layout.Commit, LaneFileLayout.PathOf(File), CancellationToken.None);
        return LaneFileContent.Classify(null, modified).IsBinary;
    }

    private LaneContentReader NewReader() => new(_git, new RuntimeCaches(TimeProvider.System), _buffers);
}
