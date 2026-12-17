using Laneforge.App.Mediator;
using Laneforge.App.Workspaces.Lanes.Files;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class LaneValidationRulesTests
{
    [Theory]
    [InlineData("src/app.cs", true)]
    [InlineData("README.md", true)]
    [InlineData("", false)]
    [InlineData("/etc/passwd", false)]
    [InlineData("../outside.txt", false)]
    [InlineData("src/../app.cs", false)]
    [InlineData("src/./app.cs", false)]
    [InlineData("src//app.cs", false)]
    [InlineData("src\\app.cs", false)]
    [InlineData("src/", false)]
    public void Repository_paths_must_stay_inside_the_repository(string path, bool valid) =>
        LaneValidationRules.IsRepositoryRelative(path).Should().Be(valid);

    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef01234567", true)]
    [InlineData("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", true)]
    [InlineData("0123456789ABCDEF0123456789ABCDEF01234567", false)]
    [InlineData("0123456", false)]
    [InlineData("HEAD", false)]
    public void Commit_ids_must_be_full_lowercase_hashes(string sha, bool valid)
    {
        var errors = new ValidationErrors();

        LaneValidationRules.CommitSha(ref errors, sha, "Sha");

        errors.HasErrors.Should().Be(!valid);
    }
}
