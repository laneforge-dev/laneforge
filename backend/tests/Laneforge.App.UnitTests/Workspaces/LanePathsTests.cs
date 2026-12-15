using Laneforge.App.Workspaces.Lanes;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Testing.Fakes;
using Microsoft.Extensions.Options;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class LanePathsTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "laneforge-paths");

    private readonly RepositoryRecord _repository = new()
    {
        Id = Guid.Parse("0193b2c4-0000-7000-8000-000000000001"),
        Path = Path.Combine(Root, "code", "my-repo") + Path.DirectorySeparatorChar,
        Name = "my-repo",
        BaseBranch = "main"
    };

    [Fact]
    public void The_branch_uses_the_configured_prefix()
    {
        Paths("lf/").BranchFor("feature").Should().Be("lf/feature");
        Paths("team/").BranchFor("feature").Should().Be("team/feature");
    }

    [Fact]
    public void The_worktree_lives_under_the_data_root_per_repository_and_lane()
    {
        var path = Paths("lf/").WorktreeFor(_repository, "feature");

        path.Should().Be(Path.Combine(Root, "data", "worktrees", "my-repo-0193b2c4000070008000000000000001", "feature"));
    }

    [Fact]
    public void Two_repositories_with_the_same_folder_name_get_separate_worktrees()
    {
        var other = new RepositoryRecord { Id = Guid.NewGuid(), Path = Path.Combine(Root, "elsewhere", "my-repo"), Name = "my-repo", BaseBranch = "main" };

        Paths("lf/").WorktreeFor(other, "feature").Should().NotBe(Paths("lf/").WorktreeFor(_repository, "feature"));
    }

    private static LanePaths Paths(string prefix) =>
        new(new FakeLaneforgeDirectories(Path.Combine(Root, "data")), Options.Create(new LaneOptions { BranchPrefix = prefix }));
}
