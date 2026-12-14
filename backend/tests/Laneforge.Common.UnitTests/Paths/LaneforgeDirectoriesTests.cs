using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Paths;
using Laneforge.Testing.Files;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.UnitTests.Paths;

[Collection("Environment variables")]
public sealed class LaneforgeDirectoriesTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Environment_overrides_are_honored_and_directories_are_created()
    {
        var discovery = Path.Combine(_directory, "custom-hook.json");
        var previousData = Environment.GetEnvironmentVariable(LaneforgeEnvironment.DataDirectory);
        var previousDiscovery = Environment.GetEnvironmentVariable(LaneforgeEnvironment.DiscoveryFile);
        try
        {
            Environment.SetEnvironmentVariable(LaneforgeEnvironment.DataDirectory, _directory);
            Environment.SetEnvironmentVariable(LaneforgeEnvironment.DiscoveryFile, discovery);
            using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
            var directories = provider.GetRequiredService<ILaneforgeDirectories>();

            directories.Root.Should().Be(Path.GetFullPath(_directory));
            directories.DiscoveryFile.Should().Be(Path.GetFullPath(discovery));
            directories.EnsureCreated();
            Directory.Exists(directories.Settings).Should().BeTrue();
            Directory.Exists(directories.Attachments).Should().BeTrue();
            Directory.Exists(directories.Blobs).Should().BeTrue();
            Directory.Exists(directories.Worktrees).Should().BeTrue();
            Directory.Exists(directories.Plugins).Should().BeTrue();
        }
        finally
        {
            Environment.SetEnvironmentVariable(LaneforgeEnvironment.DataDirectory, previousData);
            Environment.SetEnvironmentVariable(LaneforgeEnvironment.DiscoveryFile, previousDiscovery);
        }
    }

    public void Dispose() => TestDirectory.Delete(_directory);
}
