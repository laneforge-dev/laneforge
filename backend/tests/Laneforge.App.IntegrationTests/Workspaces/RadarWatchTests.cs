using Laneforge.App.Workspaces.Radar;
using Laneforge.Testing.Async;
using Laneforge.Testing.Files;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class RadarWatchTests : IAsyncLifetime
{
    private static readonly Guid Repository = Guid.NewGuid();
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge-watch-").FullName;
    private readonly AppHarness _harness = AppHarness.Create().WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "true").Build();

    private RadarWatcher Watcher => _harness.Services.GetRequiredService<RadarWatcher>();
    private RadarSignals Signals => _harness.Services.GetRequiredService<RadarSignals>();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    [Fact]
    public async Task A_change_marks_only_the_lane_that_contains_the_file()
    {
        var outer = Lane("outer");
        var inner = Lane(Path.Combine("outer", "inner"));
        var other = Lane("other");
        await Watcher.SyncAsync(Repository, [outer, inner, other], TestContext.Current.CancellationToken);

        await File.WriteAllTextAsync(Path.Combine(inner.Path, "a.txt"), "x", TestContext.Current.CancellationToken);

        await UntilMarkedAsync(inner);
        Signals.DirtyStamp(outer.LaneId).Should().Be(0);
        Signals.DirtyStamp(other.LaneId).Should().Be(0);
    }

    [Fact]
    public async Task A_suspended_lane_stays_unwatched_and_its_folder_can_be_deleted()
    {
        var suspended = Lane("suspended");
        var active = Lane("active");
        await Watcher.SyncAsync(Repository, [suspended, active], TestContext.Current.CancellationToken);

        Watcher.Suspend(suspended.LaneId);
        await Watcher.SyncAsync(Repository, [suspended, active], TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(suspended.Path, "a.txt"), "x", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(active.Path, "a.txt"), "x", TestContext.Current.CancellationToken);
        await UntilMarkedAsync(active);

        Signals.DirtyStamp(suspended.LaneId).Should().Be(0);
        Directory.Delete(suspended.Path, recursive: true);
        Directory.Exists(suspended.Path).Should().BeFalse();
    }

    [Fact]
    public async Task A_forgotten_lane_is_watched_again_with_the_next_sync()
    {
        var lane = Lane("lane");
        Watcher.Suspend(lane.LaneId);
        Watcher.Forget(lane.LaneId);

        await Watcher.SyncAsync(Repository, [lane], TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(lane.Path, "a.txt"), "x", TestContext.Current.CancellationToken);

        await UntilMarkedAsync(lane);
    }

    [Fact]
    public async Task A_merge_or_commit_in_the_lane_git_folder_marks_the_lane()
    {
        var lane = Lane("worktree");
        var gitDirectory = Directory.CreateDirectory(Path.Combine(_root, "git", "worktrees", "worktree")).FullName;
        await File.WriteAllTextAsync(Path.Combine(lane.Path, ".git"), $"gitdir: {gitDirectory}\n", TestContext.Current.CancellationToken);
        await Watcher.SyncAsync(Repository, [lane], TestContext.Current.CancellationToken);

        await File.WriteAllTextAsync(Path.Combine(gitDirectory, "MERGE_HEAD"), "abc\n", TestContext.Current.CancellationToken);

        await UntilMarkedAsync(lane);
    }

    public async ValueTask DisposeAsync()
    {
        await _harness.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    private WatchedLane Lane(string name) => new(Repository, Guid.NewGuid(), Directory.CreateDirectory(Path.Combine(_root, name)).FullName);

    private Task UntilMarkedAsync(WatchedLane lane) =>
        Eventually.UntilAsync(_ => Task.FromResult(Signals.DirtyStamp(lane.LaneId) > 0), cancellationToken: TestContext.Current.CancellationToken);
}
