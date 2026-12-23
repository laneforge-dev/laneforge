namespace Laneforge.Git.IntegrationTests.GitHub;

public sealed class GitHubIssuesTests : GitHubTestBase
{
    [Fact]
    public async Task List_maps_open_issues_with_label_names()
    {
        State.WithIssues("[" + IssueJson(4, "I_kwA4", "Fix login", "Steps", """[{"id":"L1","name":"bug","color":"d73a4a"},{"id":"L2","name":"ui","color":"aaaaaa"}]""") + "," + IssueJson(5, "I_kwA5", "Docs", null, "[]") + "]");

        var issues = await GitHubRepo.Issues.ListOpenAsync(Token);

        issues.Should().HaveCount(2);
        issues[0].Should().BeEquivalentTo(new GitHubIssue("I_kwA4", 4, "Fix login", "Steps", "https://github.com/laneforge-dev/sample/issues/4", ["bug", "ui"]));
        issues[1].Body.Should().BeEmpty();
        issues[1].Labels.Should().BeEmpty();
    }

    [Fact]
    public async Task List_requests_open_issues_without_project_cards()
    {
        await GitHubRepo.Issues.ListOpenAsync(Token);

        var call = State.Calls.Should().ContainSingle(line => line.StartsWith("issue list", StringComparison.Ordinal)).Which;
        call.Should().Contain("--state open").And.Contain("--json number,id,title,body,url,labels").And.NotContain("projectCards");
    }

    [Fact]
    public async Task List_without_issues_is_empty()
    {
        (await GitHubRepo.Issues.ListOpenAsync(Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task Get_maps_one_issue()
    {
        State.WithIssue(12, IssueJson(12, "I_kw12", "Add tasks", "- [ ] one", """[{"name":"feature"}]"""));

        var issue = await GitHubRepo.Issues.GetAsync(12, Token);

        issue.Should().BeEquivalentTo(new GitHubIssue("I_kw12", 12, "Add tasks", "- [ ] one", "https://github.com/laneforge-dev/sample/issues/12", ["feature"]));
        State.Calls.Should().Contain(line => line.StartsWith("issue view 12 --json number,id,title,body,url,labels", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_unknown_number_is_null()
    {
        (await GitHubRepo.Issues.GetAsync(99, Token)).Should().BeNull();
    }

    [Fact]
    public async Task Signed_out_is_unavailable()
    {
        State.SignedOut();

        var act = () => GitHubRepo.Issues.ListOpenAsync(Token);

        (await act.Should().ThrowAsync<GitHubUnavailableException>()).Which.Access.Availability.Should().Be(GitHubAvailability.SignedOut);
    }

    private static string IssueJson(int number, string id, string title, string? body, string labels) =>
        $$"""{"number":{{number}},"id":"{{id}}","title":"{{title}}","body":{{(body is null ? "null" : $"\"{body}\"")}},"url":"https://github.com/laneforge-dev/sample/issues/{{number}}","labels":{{labels}}}""";
}
