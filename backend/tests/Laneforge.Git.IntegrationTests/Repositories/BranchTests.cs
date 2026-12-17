namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class BranchTests : GitTestBase
{
    [Fact]
    public async Task Create_outside_a_transaction()
    {
        await Repo.Branch.CreateAsync("feature", "main", Token);

        GitAssertions.HaveBranch(Repository, "feature");
    }

    [Fact]
    public async Task Create_existing_is_rejected()
    {
        var act = () => Repo.Branch.CreateAsync("main", "main", Token);

        await act.Should().ThrowAsync<GitBranchExistsException>();
    }

    [Fact]
    public async Task Delete_is_idempotent()
    {
        Repository.CreateBranch("gone");

        await Repo.Branch.DeleteAsync("gone", force: false, Token);
        await Repo.Branch.DeleteAsync("gone", force: false, Token);

        GitAssertions.HaveBranch(Repository, "gone", expected: false);
    }
}
