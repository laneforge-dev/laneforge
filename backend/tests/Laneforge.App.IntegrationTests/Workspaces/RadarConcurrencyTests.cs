using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Radar.Get;
using Laneforge.App.Workspaces.Repositories.Register;
using Laneforge.Testing.Async;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class RadarConcurrencyTests
{
    private const int ReadLimit = 2;

    [Fact]
    public async Task The_read_limit_counts_for_all_repositories_together()
    {
        await using var world = await CreateWorldAsync();
        var repositories = await RegisterWithChangedLanesAsync(world, repositories: 3, lanes: 2);
        var running = 0;
        var highest = 0;
        world.Radar.Reading = async (_, cancellationToken) =>
        {
            InterlockedMax(ref highest, Interlocked.Increment(ref running));
            await Task.Delay(TimeSpan.FromMilliseconds(30), cancellationToken);
            Interlocked.Decrement(ref running);
        };

        await Task.WhenAll(repositories.Select(repositoryId => world.Harness.RefreshRadarAsync(repositoryId)));

        highest.Should().Be(ReadLimit);
    }

    [Fact]
    public async Task A_query_during_the_first_refresh_does_not_read_the_lanes_again()
    {
        await using var world = await CreateWorldAsync();
        var repositoryId = (await RegisterWithChangedLanesAsync(world, repositories: 1, lanes: 1)).Single();
        world.Harness.Services.GetRequiredService<RadarState>().Forget(repositoryId);
        var before = world.Radar.Reads.Count;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        world.Radar.Reading = (_, cancellationToken) => release.Task.WaitAsync(cancellationToken);

        var refresh = world.Harness.RefreshRadarAsync(repositoryId);
        await Eventually.UntilAsync(() => world.Radar.Reads.Count > before, cancellationToken: TestContext.Current.CancellationToken);
        var query = world.Harness.QueryAsync(new GetRadarQuery(repositoryId));
        await Task.Delay(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);
        release.SetResult();
        await refresh;
        var snapshot = await query;

        snapshot.Lanes.Should().NotBeEmpty();
        world.Radar.Reads.Skip(before).Select(read => read.Key).Should().OnlyHaveUniqueItems();
    }

    private static Task<WorkspaceWorld> CreateWorldAsync() =>
        WorkspaceWorld.CreateAsync(builder => builder
            .WithoutRadarRefreshJob()
            .WithConfiguration("Laneforge:App:Radar:ReadParallelism", ReadLimit.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    private static async Task<IReadOnlyList<Guid>> RegisterWithChangedLanesAsync(WorkspaceWorld world, int repositories, int lanes)
    {
        var signals = world.Harness.Services.GetRequiredService<RadarSignals>();
        var ids = new List<Guid>();
        for (var index = 0; index < repositories; index++)
        {
            var path = Path.Combine(world.Root, $"repo-{index}");
            Directory.CreateDirectory(path);
            world.Git.WithRepository(path);
            var repository = (await world.Harness.SendAsync(new RegisterRepositoryCommand(path, null))).Repository;
            ids.Add(repository.Id);
            for (var lane = 0; lane < lanes; lane++)
            {
                var created = await world.CreateLaneAsync(repository.Id, $"lane-{lane}");
                signals.Bump(created.Id);
            }
        }

        return ids;
    }

    private static void InterlockedMax(ref int target, int value)
    {
        var current = Volatile.Read(ref target);
        while (value > current)
        {
            var seen = Interlocked.CompareExchange(ref target, value, current);
            if (seen == current)
            {
                return;
            }

            current = seen;
        }
    }
}
