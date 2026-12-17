using Laneforge.App.Workspaces.Repositories.Discover;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class RepositoryFolderWalkerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-walker-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Finds_repositories_up_to_the_maximum_depth_and_skips_ignored_folders()
    {
        Repository("app");
        Repository("group/service");
        Repository("a/b/c");
        Repository("a/b/c/d/too-deep");
        Repository("node_modules/package");
        Repository(".hidden/repo");
        Repository("app/nested");

        var found = RepositoryFolderWalker.Find(_root, TestContext.Current.CancellationToken);

        found.Select(folder => folder.RelativePath.Replace('\\', '/')).Should().BeEquivalentTo("app", "group/service", "a/b/c");
    }

    [Fact]
    public void The_root_itself_can_be_a_repository()
    {
        Directory.CreateDirectory(Path.Combine(_root, ".git"));

        RepositoryFolderWalker.Find(_root, TestContext.Current.CancellationToken).Should().ContainSingle().Which.RelativePath.Should().Be(".");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private void Repository(string relativePath) => Directory.CreateDirectory(Path.Combine(_root, relativePath, ".git"));
}
