namespace Laneforge.Git.IntegrationTests.GitHub;

public abstract class GitHubTestBase : GitTestBase
{
    protected GitHubTestBase()
    {
        State = new FakeGitHubState();
        Harness.Dispose();
        Harness = GitHarness.WithGitHubState(State);
        Repository.Git(null, "remote", "add", "origin", "https://github.com/laneforge-dev/sample.git");
    }

    protected FakeGitHubState State { get; }

    protected IGitHubRepository GitHubRepo => Harness.GitHub.In(Repository.Path, FakeAgentExecutables.GitHubCli);

    public override void Dispose()
    {
        base.Dispose();
        State.Dispose();
    }

    protected static string PullRequestJson(int number, string state, string? review = null, string? mergeable = "MERGEABLE", string checks = "[]") =>
        $$"""{"number":{{number}},"title":"Lane","url":"https://github.com/laneforge-dev/sample/pull/{{number}}","state":"{{state}}","isDraft":false,"reviewDecision":{{(review is null ? "null" : $"\"{review}\"")}},"mergeable":{{(mergeable is null ? "null" : $"\"{mergeable}\"")}},"statusCheckRollup":{{checks}}}""";
}
