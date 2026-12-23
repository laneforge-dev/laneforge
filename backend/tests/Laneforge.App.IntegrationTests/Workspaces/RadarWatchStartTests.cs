using Laneforge.App.Abstraction.Workspaces;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Testing.Async;
using Laneforge.Testing.Files;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class RadarWatchStartTests : IAsyncLifetime
{
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-watch-start-").FullName;
    private readonly BlockingWatchFactory _factory = new();
    private readonly AppHarness _harness;

    public RadarWatchStartTests()
    {
        _harness = AppHarness.Create()
            .WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "true")
            .WithServices(services => services.AddSingleton<IRadarLaneWatchFactory>(_factory))
            .Build();
    }

    private RadarWatcher Watcher => _harness.Services.GetRequiredService<RadarWatcher>();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    [Fact]
    public async Task A_slow_watch_start_keeps_the_thread_pool_free()
    {
        var lane = Lane("slow");

        var sync = Watcher.SyncAsync(lane.RepositoryId, [lane], TestContext.Current.CancellationToken);
        await _factory.Started.WaitAsync(TestTimeouts.Default, TestContext.Current.CancellationToken);

        sync.IsCompleted.Should().BeFalse();
        _factory.StartedOnThreadPool.Should().BeFalse();
        _factory.Release();
        await sync;
    }

    [Fact]
    public async Task A_lane_suspended_during_a_watch_start_is_not_watched_afterwards()
    {
        var lane = Lane("suspended");
        var sync = Watcher.SyncAsync(lane.RepositoryId, [lane], TestContext.Current.CancellationToken);
        await _factory.Started.WaitAsync(TestTimeouts.Default, TestContext.Current.CancellationToken);

        var suspend = Task.Run(() => Watcher.Suspend(lane.LaneId), TestContext.Current.CancellationToken);
        _factory.Release();
        await sync;
        await suspend;

        _factory.OpenWatches.Should().Be(0);
    }

    public async ValueTask DisposeAsync()
    {
        _factory.Release();
        await _harness.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    private WatchedLane Lane(string name) => new(Guid.NewGuid(), Guid.NewGuid(), Directory.CreateDirectory(Path.Combine(_root, name)).FullName);
}
