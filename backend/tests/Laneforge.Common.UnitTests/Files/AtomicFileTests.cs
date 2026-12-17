using Laneforge.Common.Files;
using Laneforge.Testing.Files;

namespace Laneforge.Common.UnitTests.Files;

public sealed class AtomicFileTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task WriteAsync_replaces_existing_content()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        await File.WriteAllTextAsync(path, "old", TestContext.Current.CancellationToken);

        await AtomicFile.WriteAsync(path, "new"u8.ToArray(), AtomicFileOptions.Default, TimeProvider.System, TestContext.Current.CancellationToken);

        (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).Should().Be("new");
        Directory.EnumerateFiles(_directory, "*.tmp").Should().BeEmpty();
    }

    [Fact]
    public async Task OwnerOnly_sets_0600_on_unix()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var path = Path.Combine(_directory, "secret.json");

        await AtomicFile.WriteAsync(path, "secret"u8.ToArray(), AtomicFileOptions.OwnerOnly, TimeProvider.System, TestContext.Current.CancellationToken);

        File.GetUnixFileMode(path).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    [Fact]
    public async Task FileMoves_retries_a_locked_windows_target()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Directory.CreateDirectory(_directory);
        var source = Path.Combine(_directory, "source.txt");
        var destination = Path.Combine(_directory, "destination.txt");
        await File.WriteAllTextAsync(source, "new", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(destination, "old", TestContext.Current.CancellationToken);
        var locked = new FileStream(destination, FileMode.Open, FileAccess.Read, FileShare.None);
        var move = FileMoves.MoveAsync(source, destination, overwrite: true, TimeProvider.System, TestContext.Current.CancellationToken);

        await Task.Delay(TimeSpan.FromMilliseconds(150), TestContext.Current.CancellationToken);
        await locked.DisposeAsync();
        await move;

        File.ReadAllText(destination).Should().Be("new");
    }

    public void Dispose() => TestDirectory.Delete(_directory);
}
