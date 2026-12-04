using Laneforge.Core.Common.FileSystem;

namespace Laneforge.Core.UnitTests.Tests.Common;

public sealed class FileMovesTests : IDisposable
{
    private static readonly TimeSpan[] RetryDelays = [.. Enumerable.Repeat(TimeSpan.FromMilliseconds(100), 10)];

    private readonly string _folder = Directory.CreateDirectory(
        Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"))).FullName;

    private string Source => Path.Combine(_folder, "source.txt");

    private string Destination => Path.Combine(_folder, "destination.txt");

    [Fact]
    public void Move_Should_ReplaceDestination_When_NothingHoldsTheFiles()
    {
        File.WriteAllText(Source, "new");
        File.WriteAllText(Destination, "old");

        FileMoves.Move(Source, Destination, RetryDelays);

        File.ReadAllText(Destination).Should().Be("new");
        File.Exists(Source).Should().BeFalse();
    }

    [Fact]
    public async Task Move_Should_Retry_When_DestinationIsBrieflyOpen()
    {
        File.WriteAllText(Source, "new");
        File.WriteAllText(Destination, "old");
        var handle = new FileStream(Destination, FileMode.Open, FileAccess.Read, FileShare.Read);
        var release = ReleaseLaterAsync(handle);

        FileMoves.Move(Source, Destination, RetryDelays);
        await release;

        File.ReadAllText(Destination).Should().Be("new");
    }

    [Fact]
    public async Task Move_Should_Retry_When_SourceIsBrieflyLocked()
    {
        File.WriteAllText(Source, "new");
        var handle = new FileStream(Source, FileMode.Open, FileAccess.Read, FileShare.None);
        var release = ReleaseLaterAsync(handle);

        FileMoves.Move(Source, Destination, RetryDelays);
        await release;

        File.ReadAllText(Destination).Should().Be("new");
    }

    [Fact]
    public void Move_Should_ThrowAfterLastRetry_When_SourceStaysLocked()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows locks files that another handle has open.");
        File.WriteAllText(Source, "new");
        using var handle = new FileStream(Source, FileMode.Open, FileAccess.Read, FileShare.None);

        var act = () => FileMoves.Move(Source, Destination, [TimeSpan.Zero, TimeSpan.Zero]);

        act.Should().Throw<IOException>();
    }

    [Fact]
    public void Move_Should_NotRetry_When_SourceIsMissing()
    {
        var act = () => FileMoves.Move(Source, Destination, RetryDelays);

        act.Should().Throw<FileNotFoundException>();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static async Task ReleaseLaterAsync(FileStream handle)
    {
        await Task.Delay(300, TestContext.Current.CancellationToken);
        await handle.DisposeAsync();
    }
}
