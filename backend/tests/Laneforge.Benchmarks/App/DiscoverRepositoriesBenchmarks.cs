using BenchmarkDotNet.Attributes;
using Laneforge.App.Workspaces.Repositories.Discover;
using Laneforge.Testing.Files;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

public class DiscoverRepositoriesBenchmarks : BenchmarkBase
{
    private const int RepositoryCount = 20;

    private readonly List<GitTestRepository> _repositories = [];
    private AppHarness _harness = null!;
    private string _root = "";

    [GlobalSetup]
    public void Setup()
    {
        _root = Path.Combine(Path.GetTempPath(), "laneforge-discover-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        for (var index = 0; index < RepositoryCount; index++)
        {
            var repository = GitTestRepository.Create();
            Directory.Move(repository.Path, Path.Combine(_root, $"repo-{index:00}"));
            _repositories.Add(repository);
        }

        _harness = AppHarness.Create().WithRealGit().Build();
        _harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _harness.DisposeAsync().AsTask().GetAwaiter().GetResult();
        foreach (var repository in _repositories)
        {
            repository.Dispose();
        }

        TestDirectory.Delete(_root);
    }

    [Benchmark]
    public async Task<int> Discover()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        var response = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new DiscoverRepositoriesQuery(_root), CancellationToken.None);
        return response.Repositories.Count;
    }
}
