using Laneforge.Git.Parsing;
using Laneforge.Git.Repositories;

namespace Laneforge.Git.IntegrationTests.Parsing;

public sealed class ForEachRefParserTests : ParserTestBase
{
    [Fact]
    public void Parses_real_output_with_head_marker_and_origin_head()
    {
        Repository.CreateBranch("feature/ä");
        Repository.AddOrigin();
        Repository.Git(null, "remote", "set-head", "origin", "main");

        var result = Parse<ForEachRefParser, ForEachRefResult>(RealGit([.. GitArguments.BranchesWithOriginHead]));

        result.CurrentBranch.Should().Be("main");
        result.OriginHeadBranch.Should().Be("main");
        result.Branches.Select(branch => branch.Name).Should().BeEquivalentTo(["feature/ä", "main"]);
        result.Branches[0].CommittedAt.Should().NotBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("*\0refs/heads/x")]
    public void Empty_and_truncated(string output) =>
        Parse<ForEachRefParser, ForEachRefResult>(output).Branches.Should().BeEmpty();
}
