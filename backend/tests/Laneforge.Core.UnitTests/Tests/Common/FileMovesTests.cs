using Laneforge.Core.Common.FileSystem;

namespace Laneforge.Core.UnitTests.Tests.Common;

public sealed class FileMovesTests : IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan[] RetryDelays = [.. Enumerable.Repeat(RetryDelay, 5)];

    private readonly string _folder = Directory.CreateDirectory(
        Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"))).FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Source => Path.Combine(_folder, "source.txt");

    private string Destination => Path.Combine(_folder, "destination.txt");

    [Fact]
    public void Move_Should_ReplaceDestination_When_NothingHoldsTheFiles()
    {
        File.WriteAllText(Source, "new");
        File.WriteAllText(Destination, "old");

        FileMoves.Move(Source, Destination, RetryDelays, new FakeTimeProvider());

        File.ReadAllText(Destination).Should().Be("new");
        File.Exists(Source).Should().BeFalse();
    }

    [Fact]
    public async Task Move_Should_Retry_When_DestinationIsBrieflyOpen()
    {
        File.WriteAllText(Source, "new");
        File.WriteAllText(Destination, "old");
        var handle = new FileStream(Destination, FileMode.Open, FileAccess.Read, FileShare.Read);

        var retried = await MoveReleasingAfterFirstAttemptAsync(handle);

        File.ReadAllText(Destination).Should().Be("new");
        retried.Should().Be(OperatingSystem.IsWindows());
    }

    [Fact]
    public async Task Move_Should_Retry_When_SourceIsBrieflyLocked()
    {
        File.WriteAllText(Source, "new");
        var handle = new FileStream(Source, FileMode.Open, FileAccess.Read, FileShare.None);

        var retried = await MoveReleasingAfterFirstAttemptAsync(handle);

        File.ReadAllText(Destination).Should().Be("new");
        retried.Should().Be(OperatingSystem.IsWindows());
    }

    [Fact]
    public void Move_Should_ThrowAfterLastRetry_When_SourceStaysLocked()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows locks files that another handle has open.");
        File.WriteAllText(Source, "new");
        using var handle = new FileStream(Source, FileMode.Open, FileAccess.Read, FileShare.None);

        var act = () => FileMoves.Move(Source, Destination, [TimeSpan.Zero, TimeSpan.Zero], new FakeTimeProvider());

        act.Should().Throw<IOException>();
    }

    [Fact]
    public void Move_Should_NotRetry_When_SourceIsMissing()
    {
        var act = () => FileMoves.Move(Source, Destination, RetryDelays, new FakeTimeProvider());

        act.Should().Throw<FileNotFoundException>();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private async Task<bool> MoveReleasingAfterFirstAttemptAsync(FileStream handle)
    {
        var timeProvider = new TimerSignalingTimeProvider();
        var move = Task.Run(() => FileMoves.Move(Source, Destination, RetryDelays, timeProvider), Token);

        await Task.WhenAny(move, timeProvider.TimerCreated).WaitAsync(Token);
        var retried = timeProvider.TimerCreated.IsCompleted;
        await handle.DisposeAsync();
        await timeProvider.AdvanceUntilCompletedAsync(move, RetryDelay, Token);
        return retried;
    }
}
