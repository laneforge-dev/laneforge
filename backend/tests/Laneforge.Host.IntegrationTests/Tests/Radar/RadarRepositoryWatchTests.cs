using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.IntegrationTests.Tests.Radar;

public sealed class RadarRepositoryWatchTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly string _repositoryPath;
    private readonly string _lanePath;
    private readonly RadarRepositoryWatch _watch;

    public RadarRepositoryWatchTests()
    {
        _repositoryPath = Directory.CreateDirectory(Path.Combine(_folder, "repo")).FullName;
        _lanePath = Directory.CreateDirectory(Path.Combine(_folder, "lane")).FullName;
        _watch = new RadarRepositoryWatch(Guid.NewGuid(), TimeSpan.FromMinutes(1), _ => { }, (_, _) => { });
    }

    [Fact]
    public void Suspend_Should_StopWatchingPath_When_PathIsWatched()
    {
        _watch.Sync([_repositoryPath, _lanePath]);

        using var suspension = _watch.Suspend(_lanePath);

        _watch.WatchedPaths.Should().Equal(_repositoryPath);
    }

    [Fact]
    public void Sync_Should_SkipSuspendedPath_When_SuspensionIsActive()
    {
        using var suspension = _watch.Suspend(_lanePath);

        _watch.Sync([_repositoryPath, _lanePath]);

        _watch.WatchedPaths.Should().Equal(_repositoryPath);
    }

    [Fact]
    public void Sync_Should_WatchPathAgain_When_SuspensionIsDisposed()
    {
        _watch.Sync([_lanePath]);
        _watch.Suspend(_lanePath).Dispose();

        _watch.Sync([_lanePath]);

        _watch.WatchedPaths.Should().Equal(_lanePath);
    }

    [Fact]
    public void Suspend_Should_AllowDeletingFolder_When_PathWasWatched()
    {
        File.WriteAllText(Path.Combine(_lanePath, "file.txt"), "content");
        _watch.Sync([_lanePath]);

        using var suspension = _watch.Suspend(_lanePath);
        Directory.Delete(_lanePath, recursive: true);

        Directory.Exists(_lanePath).Should().BeFalse();
    }

    public void Dispose()
    {
        _watch.Dispose();
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
