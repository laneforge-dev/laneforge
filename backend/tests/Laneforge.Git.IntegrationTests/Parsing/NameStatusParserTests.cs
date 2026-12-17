using Laneforge.Git.Parsing;

namespace Laneforge.Git.IntegrationTests.Parsing;

public sealed class NameStatusParserTests : ParserTestBase
{
    [Fact]
    public void Parses_added_modified_deleted_with_tab_and_quotes()
    {
        var baseCommit = Repository.Head();
        var name = OperatingSystem.IsWindows() ? "with space.txt" : "tab\there \"q\".txt";
        Repository.WriteFile(name, "x\n").WriteFile("README.md", "changed\n").DeleteFile("src/App.cs");
        Repository.CommitAll("Mixed");

        var changes = Parse<NameStatusParser, IReadOnlyList<GitFileChange>>(RealGit("diff", "--name-status", "-z", "--no-renames", baseCommit, "HEAD"));

        changes.Should().BeEquivalentTo([
            new GitFileChange("README.md", GitChangeKind.Modified),
            new GitFileChange("src/App.cs", GitChangeKind.Deleted),
            new GitFileChange(name, GitChangeKind.Added)]);
    }

    [Fact]
    public void Truncated_output_drops_incomplete_entry() =>
        Parse<NameStatusParser, IReadOnlyList<GitFileChange>>("M").Should().BeEmpty();
}
