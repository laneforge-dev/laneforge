using Laneforge.Host.Features.Radar.Options;
using Laneforge.Host.Features.Radar.Services;
using Microsoft.Extensions.Options;

namespace Laneforge.Host.IntegrationTests.Tests.Radar;

public sealed class LaneContentCacheTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "laneforge-cache-tests", Guid.NewGuid().ToString("N"));

    public LaneContentCacheTests() => Directory.CreateDirectory(_folder);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetMergeBase_Should_LoadOnce_When_RequestedTwice()
    {
        var cache = CreateCache();
        var loads = 0;

        var first = await cache.GetMergeBaseAsync("/repo", "base", "head", _ => Task.FromResult($"mb{++loads}"), Token);
        var second = await cache.GetMergeBaseAsync("/repo", "base", "head", _ => Task.FromResult($"mb{++loads}"), Token);

        first.Should().Be("mb1");
        second.Should().Be("mb1");
        loads.Should().Be(1);
    }

    [Fact]
    public async Task GetCommittedFile_Should_CacheMissingFile_When_FileIsAbsentAtCommit()
    {
        var cache = CreateCache();
        var loads = 0;

        await cache.GetCommittedFileAsync("/repo", "c1", "a.txt", _ => { loads++; return Task.FromResult<string?>(null); }, Token);
        var second = await cache.GetCommittedFileAsync("/repo", "c1", "a.txt", _ => { loads++; return Task.FromResult<string?>("x"); }, Token);

        second.Should().BeNull();
        loads.Should().Be(1);
    }

    [Fact]
    public async Task GetCommittedFile_Should_LoadAgain_When_CommitChanges()
    {
        var cache = CreateCache();

        await cache.GetCommittedFileAsync("/repo", "c1", "a.txt", _ => Task.FromResult<string?>("old"), Token);
        var next = await cache.GetCommittedFileAsync("/repo", "c2", "a.txt", _ => Task.FromResult<string?>("new"), Token);

        next.Should().Be("new");
    }

    [Fact]
    public async Task GetWorktreeFile_Should_ReturnCachedContent_When_FileIsUnchanged()
    {
        var cache = CreateCache();
        var path = WriteFile("a.txt", "one");
        var loads = 0;

        await cache.GetWorktreeFileAsync(path, _ => { loads++; return Task.FromResult<string?>("one"); }, Token);
        var second = await cache.GetWorktreeFileAsync(path, _ => { loads++; return Task.FromResult<string?>("other"); }, Token);

        second.Should().Be("one");
        loads.Should().Be(1);
    }

    [Fact]
    public async Task GetWorktreeFile_Should_Reload_When_FileStampChanges()
    {
        var cache = CreateCache();
        var path = WriteFile("a.txt", "one");
        await cache.GetWorktreeFileAsync(path, ReadAsync(path), Token);

        await File.WriteAllTextAsync(path, "changed", Token);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));

        (await cache.GetWorktreeFileAsync(path, ReadAsync(path), Token)).Should().Be("changed");
    }

    [Fact]
    public async Task GetWorktreeFile_Should_Reload_When_PathIsInvalidated()
    {
        var cache = CreateCache();
        var path = WriteFile("a.txt", "one");
        await cache.GetWorktreeFileAsync(path, _ => Task.FromResult<string?>("stale"), Token);

        cache.InvalidatePath(path, includeChildren: false);

        (await cache.GetWorktreeFileAsync(path, _ => Task.FromResult<string?>("fresh"), Token)).Should().Be("fresh");
    }

    [Fact]
    public async Task InvalidatePath_Should_DropFilesBelowFolder_When_ChildrenAreIncluded()
    {
        var cache = CreateCache();
        var inside = WriteFile("src/a.txt", "a");
        var outside = WriteFile("srcx.txt", "b");
        await cache.GetWorktreeFileAsync(inside, _ => Task.FromResult<string?>("stale"), Token);
        await cache.GetWorktreeFileAsync(outside, _ => Task.FromResult<string?>("kept"), Token);

        cache.InvalidatePath(Path.Combine(_folder, "src"), includeChildren: true);

        (await cache.GetWorktreeFileAsync(inside, _ => Task.FromResult<string?>("fresh"), Token)).Should().Be("fresh");
        (await cache.GetWorktreeFileAsync(outside, _ => Task.FromResult<string?>("reloaded"), Token)).Should().Be("kept");
    }

    [Fact]
    public async Task GetWorktreeFile_Should_ReturnNull_When_FileWasDeleted()
    {
        var cache = CreateCache();
        var path = WriteFile("a.txt", "one");
        await cache.GetWorktreeFileAsync(path, ReadAsync(path), Token);

        File.Delete(path);

        (await cache.GetWorktreeFileAsync(path, _ => Task.FromResult<string?>(null), Token)).Should().BeNull();
    }

    [Fact]
    public async Task GetCommittedFile_Should_EvictOldestEntries_When_BudgetIsExceeded()
    {
        var cache = CreateCache(budgetBytes: 10_000);
        var content = new string('x', 500);
        for (var index = 0; index < 10; index++)
        {
            await cache.GetCommittedFileAsync("/repo", "c1", $"f{index}", _ => Task.FromResult<string?>(content), Token);
        }

        var newest = await cache.GetCommittedFileAsync("/repo", "c1", "f9", _ => Task.FromResult<string?>("reloaded"), Token);
        var oldest = await cache.GetCommittedFileAsync("/repo", "c1", "f0", _ => Task.FromResult<string?>("reloaded"), Token);

        newest.Should().Be(content);
        oldest.Should().Be("reloaded");
    }

    [Fact]
    public async Task GetCommittedFile_Should_NotCache_When_ValueTakesTooMuchOfTheBudget()
    {
        var cache = CreateCache(budgetBytes: 10_000);
        var loads = 0;
        var large = new string('x', 5_000);

        await cache.GetCommittedFileAsync("/repo", "c1", "big", _ => { loads++; return Task.FromResult<string?>(large); }, Token);
        await cache.GetCommittedFileAsync("/repo", "c1", "big", _ => { loads++; return Task.FromResult<string?>(large); }, Token);

        loads.Should().Be(2);
    }

    [Fact]
    public async Task RadarRepositoryWatch_Should_ReportChangedPath_When_FileChanges()
    {
        var path = WriteFile("watched.txt", "one");
        var changed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var watch = new RadarRepositoryWatch(
            Guid.NewGuid(),
            TimeSpan.FromMinutes(1),
            _ => { },
            (fullPath, _) =>
            {
                if (fullPath.EndsWith("watched.txt", StringComparison.Ordinal))
                {
                    changed.TrySetResult(fullPath);
                }
            });
        watch.Sync([_folder]);
        await Task.Delay(200, Token);

        await File.WriteAllTextAsync(path, "two", Token);

        (await changed.Task.WaitAsync(TimeSpan.FromSeconds(10), Token)).Should().EndWith("watched.txt");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static LaneContentCache CreateCache(long budgetBytes = 64L * 1024 * 1024) =>
        new(Options.Create(new RadarOptions { ContentCacheBytes = budgetBytes }));

    private static Func<CancellationToken, Task<string?>> ReadAsync(string path) =>
        async token => await File.ReadAllTextAsync(path, token);

    private string WriteFile(string relativePath, string content)
    {
        var path = Path.Combine(_folder, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }
}
