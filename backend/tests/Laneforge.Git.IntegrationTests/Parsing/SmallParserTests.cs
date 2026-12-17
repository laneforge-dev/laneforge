using Laneforge.Git.Parsing;

namespace Laneforge.Git.IntegrationTests.Parsing;

public sealed class SmallParserTests : ParserTestBase
{
    [Fact]
    public void Merge_tree_clean_and_conflict()
    {
        Parse<MergeTreeParser, GitMergePreflight>("tree123\0").Should().BeEquivalentTo(new GitMergePreflight(true, "tree123", []));
        Parse<MergeTreeParser, GitMergePreflight>("tree123\0a.txt\0a.txt\0b.txt\0", 1).ConflictedFiles.Should().Equal("a.txt", "b.txt");
    }

    [Fact]
    public void Cat_file_missing_and_found()
    {
        var objects = Parse<CatFileBatchParser, IReadOnlyList<CatFileObject>>("abc blob 12\nHEAD:x missing\n");

        objects[0].Should().Be(new CatFileObject("abc", "blob", 12, false));
        objects[1].Missing.Should().BeTrue();
    }

    [Fact]
    public void Cat_file_contents_missing_and_cut()
    {
        var contents = Parse<CatFileContentParser, IReadOnlyList<CatFileContent>>("abc blob 3\nhi\n\nHEAD:x missing\ndef blob 10\n0123");

        contents.Should().HaveCount(3);
        contents[0].Should().Be(new CatFileContent(new CatFileObject("abc", "blob", 3, false), 11, true));
        contents[1].Object.Missing.Should().BeTrue();
        contents[2].Should().Be(new CatFileContent(new CatFileObject("def", "blob", 10, false), 42, false));
    }

    [Fact]
    public void Left_right_count()
    {
        Parse<LeftRightCountParser, GitDivergence>("3\t5\n").Should().Be(new GitDivergence(3, 5));
        var act = () => Parse<LeftRightCountParser, GitDivergence>("");
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Stash_list()
    {
        var stashes = Parse<StashListParser, IReadOnlyList<StashHeader>>("stash@{0}\u001fabc\u001fOn main: parked\u001f2026-01-01T00:00:00+00:00\n");

        stashes.Single().Should().Be(new StashHeader("stash@{0}", "abc", "main", "parked", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Reverted_commits_and_reflog_fork()
    {
        var sha = new string('a', 40);
        Parse<RevertedCommitsParser, IReadOnlyList<string>>($"x\0Revert\n\nThis reverts commit {sha}.\n\u001e").Should().Equal(sha);
        Parse<ReflogForkParser, string?>($"{sha}\0commit: x\n{sha.Replace('a', 'b')}\0branch: Created from main\n").Should().Be(sha.Replace('a', 'b'));
    }

    [Fact]
    public void Version_pull_config_and_single_line()
    {
        Parse<GitVersionParser, Version?>("git version 2.54.0 (Apple Git-155)\n").Should().Be(new Version(2, 54, 0));
        Parse<GitVersionParser, Version?>("nonsense").Should().BeNull();
        Parse<PullConfigParser, PullConfig>("pull.rebase true\npull.ff only\n").Should().Be(new PullConfig(true, true));
        Parse<SingleLineParser, string?>("abc\n", 1).Should().BeNull();
        Parse<WordsParser, IReadOnlyList<string>>("a b c\n").Should().Equal("a", "b", "c");
    }

    [Fact]
    public async Task Unexpected_output_becomes_command_exception()
    {
        var act = () => Repo.DivergenceAsync("HEAD", "HEAD", Token);

        (await act()).Should().Be(new GitDivergence(0, 0));
        var parse = () => GitParsing.Parse(new LeftRightCountParser(), GitCommand.RevList, "garbage"u8, 0);
        parse.Should().Throw<GitCommandException>();
    }
}
