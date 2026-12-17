using BenchmarkDotNet.Attributes;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "Radar refresher",
    "RadarRefresher.RefreshAsync with real git",
    87,
    "69/87-w-workspaces",
    "one repository with 30 worktree lanes built from `radar/radar-30-lanes.json` (one shared file of five and one own file per lane), refreshed with real git; `Cold` changes every lane first, `Warm` refreshes unchanged lanes")]
public class RadarRefresherBenchmarks : BenchmarkBase
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly List<Guid> _laneIds = [];
    private RadarLayout _layout = null!;
    private AppHarness _harness = null!;
    private RadarSignals _signals = null!;
    private Guid _repositoryId;

    [Params(30)]
    public int Lanes { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _layout = RadarLayout.Create(Lanes);
        _harness = AppHarness.Create()
            .WithRealGit()
            .WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "false")
            .Build();
        _harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
        _signals = _harness.Services.GetRequiredService<RadarSignals>();
        var repository = new RepositoryRecord { Id = Guid.NewGuid(), Path = _layout.Repository, Name = "repo", BaseBranch = "main", RegisteredAt = Now };
        _repositoryId = repository.Id;
        var lanes = _layout.Lanes.Select(name => new LaneRecord
        {
            Id = Guid.NewGuid(),
            RepositoryId = repository.Id,
            Kind = LaneKind.Branch,
            Status = LaneStatus.Ready,
            Name = name,
            Branch = name,
            WorktreePath = _layout.WorktreeOf(name),
            CreatedAt = Now
        }).ToArray();
        _laneIds.AddRange(lanes.Select(lane => lane.Id));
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
    public void Cleanup()
    {
        _harness.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _layout.Delete();
    }

    [Benchmark]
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
