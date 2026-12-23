using Laneforge.Common.Paths;
using Laneforge.Testing.Environment;
using Laneforge.Testing.Files;

namespace Laneforge.Common.UnitTests.Paths;

public sealed class LaneforgeDirectoriesTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Environment_overrides_are_honored_and_directories_are_created()
    {
        var discovery = Path.Combine(_directory, "custom-hook.json");
        var directories = new LaneforgeDirectories(new TestUserEnvironment(_directory)
            .With(LaneforgeEnvironment.DataDirectory, _directory)
            .With(LaneforgeEnvironment.DiscoveryFile, discovery));

        directories.Root.Should().Be(Path.GetFullPath(_directory));
        directories.DiscoveryFile.Should().Be(Path.GetFullPath(discovery));
        directories.EnsureCreated();
        Directory.Exists(directories.Settings).Should().BeTrue();
        Directory.Exists(directories.Attachments).Should().BeTrue();
        Directory.Exists(directories.Blobs).Should().BeTrue();
        Directory.Exists(directories.Worktrees).Should().BeTrue();
        Directory.Exists(directories.Plugins).Should().BeTrue();
        Directory.Exists(directories.Processes).Should().BeTrue();
    }

    [Fact]
    public void Paths_default_to_the_user_home()
    {
        var environment = new TestUserEnvironment(_directory);
        var directories = new LaneforgeDirectories(environment);

        directories.UserHome.Should().Be(environment.Home);
        directories.Root.Should().Be(Path.Combine(environment.Home, ".laneforge"));
        directories.DiscoveryFile.Should().Be(Path.Combine(environment.Home, ".laneforge", "hook.json"));
    }

    public void Dispose() => TestDirectory.Delete(_directory);
}
