using BenchmarkDotNet.Attributes;
using Laneforge.App.Workspaces.Repositories.Discover;
using Laneforge.Benchmarks.Git;
using Laneforge.Testing.Hosting;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "Discover repositories",
    "DiscoverRepositoriesHandler (via IMediator) with real git",
    87,
    "69/87-w-workspaces",
    "the fixture folder `discover/` with 20 repositories (half of them one level deeper) and one plain folder, discovered with real git")]
public class DiscoverRepositoriesBenchmarks : BenchmarkBase
{
    private AppHarness _harness = null!;
    private string _root = "";

    [GlobalSetup]
    public void Setup()
    {
        _root = Path.Combine(BenchmarkFixtures.Root, "discover");
        _harness = AppHarness.Create().WithRealGit().Build();
        _harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
        using var counter = new GitSpawnCounter();
        var found = Discover().GetAwaiter().GetResult();
        BenchmarkCounters.Write($"{nameof(DiscoverRepositoriesBenchmarks)}.{nameof(Discover)}", "git spawns", counter.Count);
        BenchmarkCounters.Write($"{nameof(DiscoverRepositoriesBenchmarks)}.{nameof(Discover)}", "repositories", found);
    }

    [GlobalCleanup]
    public void Cleanup() => _harness.DisposeAsync().AsTask().GetAwaiter().GetResult();

    [Benchmark]
    public async Task<int> Discover()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        var response = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new DiscoverRepositoriesQuery(_root), CancellationToken.None);
        return response.Repositories.Count;
    }
}
