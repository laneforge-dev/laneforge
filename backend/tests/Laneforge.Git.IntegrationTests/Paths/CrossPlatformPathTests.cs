using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Git.IntegrationTests.Paths;

public sealed class CrossPlatformPathTests : GitTestBase
{
    [Theory]
    [InlineData("with space.txt")]
    [InlineData("ä 日本.txt")]
    [InlineData("quote'and\"double.txt")]
    public async Task Special_names_round_trip(string name)
    {
        if (OperatingSystem.IsWindows() && name.Contains('"'))
        {
            return;
        }

        var baseCommit = Repository.Head();
        Repository.WriteFile(name, "x\n");

        (await Repo.ChangesAsync(GitDiffRange.WorkingTree("HEAD"), Token)).Should().Equal(new GitFileChange(name, GitChangeKind.Added));
        await Repo.CommitAsync(new GitCommitRequest("Special", [name]), Token);
        (await Repo.DiffAsync(GitDiffRange.Committed(baseCommit, "HEAD"), Token)).Single().Path.Should().Be(name);
    }

    [Fact]
    public void Private_var_alias_is_the_same_path()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        var rules = Harness.Services.GetRequiredService<IPathRules>();

        rules.AreSame("/private/var/folders/x", "/var/folders/x").Should().BeTrue();
    }

    [Fact]
    public async Task Case_variants_share_one_lock_key_on_case_insensitive_systems()
    {
        if (OperatingSystem.IsLinux())
        {
            return;
        }

        var upper = Repository.Path.ToUpperInvariant();
        if (!Directory.Exists(upper))
        {
            return;
        }

        Repository.WriteFile("a.txt", "a\n");
        await Task.WhenAll(
            Git.In(upper).StatusAsync(new GitStatusOptions(null), Token),
            Repo.CommitAsync(new GitCommitRequest("Case", []), Token));

        Repository.Git(null, "log", "-1", "--format=%s").Trim().Should().Be("Case");
    }

    [Fact]
    public async Task Staging_lives_under_git_folder_on_same_volume()
    {
        var journal = new RecordingGitJournal();
        var lane = Path.Combine(Repository.RootPath, "lanes", "x");

        await Git.BeginTransaction(journal).In(Repository.Path).Worktree.AddAsync(new GitWorktreeAdd(lane, "x", "main"), Token);

        Repository.Git(null, "worktree", "list", "--porcelain").Should().Contain(Path.Combine(".git", "laneforge", "staging").Replace('\\', '/'));
    }
}
