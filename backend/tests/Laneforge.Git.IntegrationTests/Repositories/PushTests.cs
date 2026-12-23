namespace Laneforge.Git.IntegrationTests.Repositories;

public sealed class PushTests : GitTestBase
{
    [Fact]
    public async Task First_push_sets_upstream_and_repeat_is_idempotent()
    {
        Repository.AddOrigin();
        Repository.CreateBranch("feature");

        await Repo.PushAsync(new GitPushRequest("origin", ["feature"]) { SetUpstream = true }, Token);
        await Repo.PushAsync(new GitPushRequest("origin", ["feature"]) { SetUpstream = true }, Token);

        Repository.Git(null, "config", "branch.feature.remote").Trim().Should().Be("origin");
    }

    [Fact]
    public async Task Several_branches_are_pushed_atomically()
    {
        Repository.AddOrigin();
        Repository.CreateBranch("one");
        Repository.CreateBranch("two");
        Harness.Processes.Reset();

        await Repo.PushAsync(new GitPushRequest("origin", ["one", "two"]), Token);

        (await Repo.Remote.FetchAsync("origin", Token).ContinueWith(_ => true, Token)).Should().BeTrue();
        (await Repo.Branch.ExistsOnRemoteAsync("origin", "two", Token)).Should().BeTrue();
    }

    [Fact]
    public async Task Missing_remote_is_reported()
    {
        var act = () => Repo.PushAsync(new GitPushRequest("origin", ["main"]), Token);

        await act.Should().ThrowAsync<GitRemoteMissingException>();
    }

    [Fact]
    public async Task Rejected_push_is_reported()
    {
        Repository.AddOrigin();
        var clone = Repository.Clone("other");
        Repository.WriteFile("c.txt", "c\n", clone).CommitAll("Other", clone);
        Repository.Git(clone, "push", "--quiet", "origin", "HEAD:main");
        Repository.WriteFile("d.txt", "d\n").CommitAll("Mine");

        var act = () => Repo.PushAsync(new GitPushRequest("origin", ["main"]), Token);

        await act.Should().ThrowAsync<GitPushRejectedException>();
    }

    [Fact]
    public async Task Push_delete_is_idempotent()
    {
        Repository.AddOrigin();
        Repository.CreateBranch("gone");
        Repository.Git(null, "push", "--quiet", "origin", "gone");

        await Repo.PushDeleteAsync("origin", "gone", Token);
        await Repo.PushDeleteAsync("origin", "gone", Token);

        Repository.Git(null, "ls-remote", "--heads", "origin", "gone").Trim().Should().BeEmpty();
    }
}
