using BenchmarkDotNet.Attributes;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

public class RadarRefresherBenchmarks : BenchmarkBase
{
    private const string RepositoryPath = "/bench/repo";
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly List<Guid> _laneIds = [];
    private AppHarness _harness = null!;
    private RadarSignals _signals = null!;
    private Guid _repositoryId;

    [Params(30)]
    public int Lanes { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var git = new FakeGit().WithRepository(RepositoryPath);
        var radar = new FakeConflictRadar();
        _harness = AppHarness.Create()
            .WithGit(git)
            .WithConflictRadar(radar)
            .WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "false")
            .Build();
        _harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
        _signals = _harness.Services.GetRequiredService<RadarSignals>();
        var repository = new RepositoryRecord { Id = Guid.NewGuid(), Path = RepositoryPath, Name = "repo", BaseBranch = "main", RegisteredAt = Now };
        _repositoryId = repository.Id;
        var lanes = new List<LaneRecord>(Lanes);
        for (var index = 0; index < Lanes; index++)
        {
            var name = $"lane-{index}";
            git.State.Branches[RepositoryPath][name] = FakeGitState.NewSha();
            var lane = new LaneRecord
            {
                Id = Guid.NewGuid(),
                RepositoryId = repository.Id,
                Kind = LaneKind.Branch,
                Status = LaneStatus.Ready,
                Name = name,
                Branch = name,
                WorktreePath = $"/bench/worktrees/{name}",
                CreatedAt = Now
            };
            lanes.Add(lane);
            _laneIds.Add(lane.Id);
            radar.WithLaneFiles(lane.Id,
                new RadarChangedFile($"src/shared/file-{index % 5}.cs", GitChangeKind.Modified, true, false, 4, 2),
                new RadarChangedFile($"src/lane-{index}/own.cs", GitChangeKind.Added, true, true, 20, 0));
        }

        CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            foreach (var lane in lanes)
            {
                work.Store.Lanes.Add(lane);
            }
        }).GetAwaiter().GetResult();
        RefreshAsync().GetAwaiter().GetResult();
    }

    [GlobalCleanup]
    public void Cleanup() => _harness.DisposeAsync().AsTask().GetAwaiter().GetResult();

    [Benchmark(Baseline = true)]
    public Task Cold()
    {
        foreach (var laneId in _laneIds)
        {
            _signals.Bump(laneId);
        }

        return RefreshAsync();
    }

    [Benchmark]
    public Task Warm() => RefreshAsync();

    private async Task RefreshAsync()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RadarRefresher>().RefreshAsync(_repositoryId, CancellationToken.None);
    }

    private async Task CommitAsync(Action<IUnitOfWork> change)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        change(work);
        await work.CommitAsync(CancellationToken.None);
    }
}
