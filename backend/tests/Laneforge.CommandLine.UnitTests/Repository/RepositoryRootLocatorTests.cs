using Laneforge.CommandLine.Exceptions;
using Laneforge.CommandLine.Repository;
using Laneforge.Testing.Files;

namespace Laneforge.CommandLine.UnitTests.Repository;

public sealed class RepositoryRootLocatorTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "command-line", Guid.NewGuid().ToString("N"));

    [Fact]
    public void The_root_is_the_folder_that_holds_the_backend_solution()
    {
        Directory.CreateDirectory(Path.Combine(_root, "backend"));
        File.WriteAllText(Path.Combine(_root, "backend", "Laneforge.slnx"), "<Solution />");
        var nested = Directory.CreateDirectory(Path.Combine(_root, "backend", "tools", "Some.Tool")).FullName;

        RepositoryRootLocator.FindAbove(nested).Should().Be(new DirectoryInfo(_root).FullName);
    }

    [Fact]
    public void A_folder_outside_a_repository_is_not_found()
    {
        var outside = Directory.CreateDirectory(Path.Combine(_root, "outside")).FullName;

        var exception = FluentActions.Invoking(() => RepositoryRootLocator.FindAbove(outside))
            .Should().Throw<RepositoryRootNotFoundException>().Which;

        exception.Kind.Should().Be(LaneforgeErrorKind.NotFound);
        exception.Message.Should().Be($"no Laneforge repository above {outside}");
        exception.Values.Should().ContainKey("start").WhoseValue.Should().Be(outside);
    }

    public void Dispose() => TestDirectory.Delete(_root);
}
