namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class SummaryTests : GitTestBase
{
    [Fact]
    public async Task Summary_reports_top_level_branch_and_base()
    {
        var summary = await Repo.SummaryAsync(Token);

        GitAssertions.SamePath(summary.Path, Repository.Path).Should().BeTrue();
        summary.Branch.Should().Be("main");
        summary.BaseBranch.Should().Be("main");
        summary.LastCommitAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Top_level_is_null_outside_a_repository()
    {
        var folder = Path.Combine(Repository.RootPath, "plain");
        Directory.CreateDirectory(folder);

        (await Git.In(folder).TopLevelAsync(Token)).Should().BeNull();
    }

    [Fact]
    public async Task Summary_runs_two_processes()
    {
        Harness.Processes.Reset();

        await Repo.SummaryAsync(Token);

        Harness.Processes.Count.Should().Be(2);
    }
}
