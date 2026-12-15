using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Git;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Repositories.Endpoints.DiscoverRepositories;
using Laneforge.Tests.Shared;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("DiscoverRepositoriesQueryHandler (via IMediator) -> RepositoryDiscovery.DiscoverAsync with real git")]
public class DiscoverRepositoriesBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;
    private CountingGitCommandRunner _counter = null!;
    private string _root = "";

    [GlobalSetup]
    public void Setup()
    {
        _root = Path.Combine(BenchmarkFixtures.Root, "discover");
        _host = OldHost.Start(services =>
        {
            services.RemoveAll<IGitCommandRunner>();
            services.AddSingleton<IGitCommandRunner>(provider =>
            {
                _counter = new CountingGitCommandRunner(new IsolatedGitCommandRunner(new GitCommandRunner(provider.GetRequiredService<IGitPlatformProfile>())));
                return _counter;
            });
        });
        _host.Services.GetRequiredService<IGitCommandRunner>();
        _counter.Counting = true;
        var found = Discover().GetAwaiter().GetResult();
        _counter.Counting = false;
        BenchmarkCounters.Write($"{nameof(DiscoverRepositoriesBenchmarks)}.{nameof(Discover)}", "git spawns", _counter.Count);
        BenchmarkCounters.Write($"{nameof(DiscoverRepositoriesBenchmarks)}.{nameof(Discover)}", "repositories", found);
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public Task<int> Discover() =>
        _host.InScopeAsync(async services =>
        {
            var response = await services.GetRequiredService<IMediator>().Send(new DiscoverRepositoriesQuery(_root), CancellationToken.None);
            return response.Repositories.Count;
        });
}
