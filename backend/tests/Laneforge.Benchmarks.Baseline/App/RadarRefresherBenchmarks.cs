using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Radar.Models;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Abstraction.Radar;
using Laneforge.Host.Features.Radar.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("ConflictRadarService.RefreshAsync -> ConflictRadarAnalyzer.AnalyzeAsync with real git")]
public class RadarRefresherBenchmarks : BenchmarkBase
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private RadarLayout _layout = null!;
    private OldHost _host = null!;
    private ILaneContentCache _cache = null!;
    private RadarRepository _repository = null!;

    [Params(30)]
    public int Lanes { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _layout = RadarLayout.Create(Lanes);
        _host = OldHost.Start(settings: new Dictionary<string, string?> { ["RadarOptions:WatchFileSystem"] = "false" });
        _cache = _host.Services.GetRequiredService<ILaneContentCache>();
        var repository = new StoredRepository(Guid.NewGuid(), _layout.Repository, "repo", "main", Now);
        _repository = new RadarRepository(repository.Id, repository.Path, repository.BaseBranch);
        _host.Commit(database =>
        {
            database.Repositories.Add(repository);
            foreach (var name in _layout.Lanes)
            {
                database.Lanes.Add(new StoredLane(Guid.NewGuid(), repository.Id, name, name, _layout.WorktreeOf(name), Now));
            }
        });
        RefreshAsync().GetAwaiter().GetResult();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _host.Dispose();
        _layout.Delete();
    }

    [Benchmark]
    public Task Cold()
    {
        foreach (var name in _layout.Lanes)
        {
            _cache.InvalidatePath(_layout.WorktreeOf(name), true);
        }

        return RefreshAsync();
    }

    [Benchmark]
    public Task Warm() => RefreshAsync();

    private Task<int> RefreshAsync() =>
        _host.InScopeAsync(async services =>
        {
            var snapshot = await services.GetRequiredService<ConflictRadarService>().RefreshAsync(_repository, CancellationToken.None);
            return snapshot.Lanes.Count;
        });
}
