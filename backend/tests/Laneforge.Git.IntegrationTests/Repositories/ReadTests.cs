namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class ReadTests : GitTestBase
{
    [Fact]
    public async Task Lists_branches_and_current()
    {
        Repository.CreateBranch("feature");

        var branches = await Repo.Branch.ListAsync(Token);

        branches.Select(branch => branch.Name).Should().BeEquivalentTo(["feature", "main"]);
        (await Repo.Branch.CurrentAsync(Token)).Should().Be("main");
        (await Repo.Branch.HeadAsync("feature", Token)).Should().Be(Repository.Head());
        (await Repo.Branch.HeadAsync("missing", Token)).Should().BeNull();
    }

    [Fact]
    public async Task Lists_worktrees()
    {
        var lane = Repository.AddWorktree("lane one", "feature");

        var worktrees = await Repo.Worktree.ListAsync(Token);

        worktrees.Should().HaveCount(2);
        worktrees[0].IsMain.Should().BeTrue();
        worktrees[1].Branch.Should().Be("feature");
        GitAssertions.SamePath(worktrees[1].Path, lane).Should().BeTrue();
    }

    [Fact]
    public async Task Diff_reports_hunks_and_counts()
    {
        var baseCommit = Repository.Head();
        Repository.WriteFile("README.md", "# Test\nmore\n").WriteFile("new.txt", "a\nb\n").CommitAll("Change");

        var diffs = await Repo.DiffAsync(GitDiffRange.Committed(baseCommit, "HEAD"), Token);

        diffs.Should().HaveCount(2);
        var readme = diffs.Single(diff => diff.Path == "README.md");
        readme.Additions.Should().Be(1);
        readme.Hunks.Should().ContainSingle().Which.Should().Be(new GitLineRange(1, 1, true));
        diffs.Single(diff => diff.Path == "new.txt").Additions.Should().Be(2);
    }

    [Fact]
    public async Task Changes_committed_and_working_tree()
    {
        var baseCommit = Repository.Head();
        Repository.WriteFile("committed.txt", "x\n").CommitAll("Commit");
        Repository.DeleteFile("README.md");
        Repository.WriteFile("untracked.txt", "x\n");

        var committed = await Repo.ChangesAsync(GitDiffRange.Committed(baseCommit, "HEAD"), Token);
        var workingTree = await Repo.ChangesAsync(GitDiffRange.WorkingTree("HEAD"), Token);
        var sinceBase = await Repo.ChangesAsync(GitDiffRange.WorkingTree(baseCommit), Token);

        committed.Should().Equal(new GitFileChange("committed.txt", GitChangeKind.Added));
        workingTree.Should().BeEquivalentTo([new GitFileChange("README.md", GitChangeKind.Deleted), new GitFileChange("untracked.txt", GitChangeKind.Added)]);
        sinceBase.Select(change => change.Path).Should().BeEquivalentTo(["committed.txt", "README.md", "untracked.txt"]);
    }

    [Fact]
    public async Task Log_with_files()
    {
        var baseCommit = Repository.Head();
        Repository.WriteFile("ä file.txt", "x\n").CommitAll("Unicode file");

        var commits = await Repo.LogAsync(new GitLogRange(baseCommit, "HEAD", 10), Token);

        commits.Should().ContainSingle();
        commits[0].Subject.Should().Be("Unicode file");
        commits[0].Author.Should().Be("Laneforge Test");
        commits[0].Files.Should().Equal(new GitFileChange("ä file.txt", GitChangeKind.Added));
    }

    [Fact]
    public async Task Stash_list_and_files()
    {
        Repository.WithStash("parked work");

        var entries = await Repo.Stash.ListAsync(includeFiles: true, Token);

        entries.Should().ContainSingle();
        entries[0].Message.Should().Be("parked work");
        entries[0].Branch.Should().Be("main");
        entries[0].Files.Select(file => file.Path).Should().Contain("stashed.txt");
    }

    [Fact]
    public async Task Show_text_missing_too_large_and_binary()
    {
        Repository.WriteFile("big.txt", new string('x', 4096)).CommitAll("Big");
        File.WriteAllBytes(Path.Combine(Repository.Path, "blob.bin"), [1, 0, 2]);
        Repository.CommitAll("Binary");

        using (var text = await Repo.ShowAsync("HEAD", "README.md", GitShowOptions.Default, Token))
        {
            text!.Kind.Should().Be(GitFileContentKind.Text);
            System.Text.Encoding.UTF8.GetString(text.Content!.WrittenSpan).Should().Be("# Test\n");
        }

        (await Repo.ShowAsync("HEAD", "missing.txt", GitShowOptions.Default, Token)).Should().BeNull();
        using (var large = await Repo.ShowAsync("HEAD", "big.txt", new GitShowOptions(100), Token))
        {
            large!.Kind.Should().Be(GitFileContentKind.TooLarge);
            large.Content.Should().BeNull();
        }

        using var binary = await Repo.ShowAsync("HEAD", "blob.bin", GitShowOptions.Default, Token);
        binary!.Kind.Should().Be(GitFileContentKind.Binary);
    }

    [Fact]
    public async Task Show_pair()
    {
        var baseCommit = Repository.Head();
        Repository.WriteFile("README.md", "# Changed\n").CommitAll("Change");

        using var pair = await Repo.ShowPairAsync(baseCommit, "HEAD", "README.md", GitShowOptions.Default, Token);

        System.Text.Encoding.UTF8.GetString(pair.Base!.Content!.WrittenSpan).Should().Be("# Test\n");
        System.Text.Encoding.UTF8.GetString(pair.Head!.Content!.WrittenSpan).Should().Be("# Changed\n");
    }

    [Fact]
    public async Task Show_and_show_pair_start_one_git_process()
    {
        var baseCommit = Repository.Head();
        Repository.WriteFile("README.md", "# Changed\n").CommitAll("Change");
        Harness.Processes.Reset();

        using (await Repo.ShowAsync("HEAD", "README.md", GitShowOptions.Default, Token))
        {
        }

        using (await Repo.ShowPairAsync(baseCommit, "HEAD", "README.md", GitShowOptions.Default, Token))
        {
        }

        Harness.Processes.Started.Should().Equal("cat-file", "cat-file");
    }

    [Fact]
    public async Task Show_pair_reads_the_head_after_a_too_large_base()
    {
        Repository.WriteFile("file.txt", new string('x', 64 * 1024)).CommitAll("Big");
        var baseCommit = Repository.Head();
        Repository.WriteFile("file.txt", "small\n").CommitAll("Small");

        using var pair = await Repo.ShowPairAsync(baseCommit, "HEAD", "file.txt", new GitShowOptions(100), Token);

        pair.Base!.Kind.Should().Be(GitFileContentKind.TooLarge);
        pair.Base.Size.Should().Be(64 * 1024);
        pair.Head!.Kind.Should().Be(GitFileContentKind.Text);
        System.Text.Encoding.UTF8.GetString(pair.Head.Content!.WrittenSpan).Should().Be("small\n");
    }

    [Fact]
    public async Task Parents_fork_point_divergence_and_reverts()
    {
        var first = Repository.Head();
        var lane = Repository.AddWorktree("lane", "feature");
        Repository.WriteFile("feature.txt", "x\n", lane).CommitAll("Feature", lane);
        Repository.WriteFile("base.txt", "x\n").CommitAll("Base");
        var reverted = Repository.Head();
        Repository.Git(null, "revert", "--no-edit", "HEAD");

        (await Repo.ParentsAsync(reverted, Token)).Should().Equal(first);
        (await Repo.ParentsAsync("0000000000000000000000000000000000000000", Token)).Should().BeNull();
        (await Repo.Branch.ForkPointAsync("feature", Token)).Should().Be(first);
        (await Repo.DivergenceAsync("main", "feature", Token)).Should().Be(new GitDivergence(2, 1));
        (await Repo.MergeBaseAsync("main", "feature", Token)).Should().Be(first);
        (await Repo.RevertedCommitsAsync(first, "main", Token)).Should().Equal(reverted);
        (await Repo.RevParseAsync("missing", Token)).Should().BeNull();
    }

    [Fact]
    public async Task Remote_default_branch_and_url()
    {
        var origin = Repository.AddOrigin();
        Repository.Git(null, "remote", "set-head", "origin", "main");

        (await Repo.Remote.DefaultBranchAsync("origin", Token)).Should().Be("main");
        (await Repo.Remote.UrlAsync("origin", Token)).Should().Be(origin);
        (await Repo.Remote.UrlAsync("upstream", Token)).Should().BeNull();
        (await Repo.Branch.ExistsOnRemoteAsync("origin", "main", Token)).Should().BeTrue();
    }
}
