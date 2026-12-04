using Laneforge.Contracts.Features.Agents.Endpoints.CreatePullRequest;
using Laneforge.Host.Abstraction.PullRequests;
using Laneforge.Host.Features.Agents.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class CreatePullRequestTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreatePullRequest_Should_RequireConfirmation_ThenPushAndCreateWithConfiguredGitHubCli()
    {
        using var repository = GitTestRepository.Create();
        var gitHubCli = FakeAgents.GitHubCli;
        var runner = new FakePullRequestProcessRunner(gitHubCli);
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["GitHubCliOptions:ExecutablePath"] = gitHubCli },
            configureServices: services =>
            {
                services.RemoveAll<IPullRequestProcessRunner>();
                services.AddSingleton<IPullRequestProcessRunner>(runner);
            },
            cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "pr-test", "Build PR feature", Token);

        using var denied = await PostAsync(server.Client, session.Id, false);

        denied.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(denied, Token)).ErrorCode.Should().Be(ErrorCodes.PullRequestConfirmationRequired);
        runner.Invocations.Should().BeEmpty();

        using var created = await PostAsync(server.Client, session.Id, true);
        var response = await created.Content.ReadFromJsonAsync(
            LaneforgeJsonContext.Default.CreatePullRequestResponse,
            Token);

        created.StatusCode.Should().Be(HttpStatusCode.OK);
        response!.Url.Should().Be("https://github.com/laneforge-dev/laneforge/pull/42");
        runner.Invocations.Select(invocation => $"{invocation.Executable} {string.Join(' ', invocation.Arguments)}")
            .Should().ContainInOrder(
                "git status --porcelain",
                "git branch --show-current",
                "git rev-list --count main..HEAD",
                "git remote get-url origin",
                "git rev-parse --verify refs/remotes/origin/main",
                $"{gitHubCli} --version",
                $"{gitHubCli} auth status",
                "git push --set-upstream origin lf/pr-test",
                $"{gitHubCli} pr create --base main --head lf/pr-test --title Build PR feature --body Tested by Laneforge");
        runner.Invocations.Should().NotContain(invocation => invocation.Executable == "gh");
    }

    [Fact]
    public async Task CreatePullRequest_Should_NotPush_WhenWorkingTreeIsDirty()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgents.GitHubCli, dirty: true);
        await using var server = await HostTestServer.StartAsync(
            configureServices: services =>
            {
                services.RemoveAll<IPullRequestProcessRunner>();
                services.AddSingleton<IPullRequestProcessRunner>(runner);
            },
            cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "dirty-pr", "Build PR feature", Token);

        using var response = await PostAsync(server.Client, session.Id, true);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.PullRequestWorkingTreeDirty);
        runner.Invocations.Should().ContainSingle();
        runner.Invocations.Should().NotContain(invocation => invocation.Arguments.Contains("push"));
    }

    [Fact]
    public async Task CreatePullRequest_Should_FailWithoutPushing_WhenGitHubCliCannotBeResolved()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgents.GitHubCli);
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["GitHubCliOptions:ExecutablePath"] = "/nonexistent/gh" },
            configureServices: services =>
            {
                services.RemoveAll<IPullRequestProcessRunner>();
                services.AddSingleton<IPullRequestProcessRunner>(runner);
            },
            cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "no-gh", "Build PR feature", Token);

        using var response = await PostAsync(server.Client, session.Id, true);

        response.StatusCode.Should().Be(HttpStatusCode.FailedDependency);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.PullRequestGitHubCliUnavailable);
        runner.Invocations.Should().OnlyContain(invocation => invocation.Executable == "git");
        runner.Invocations.Should().NotContain(invocation => invocation.Arguments.Contains("push"));
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, Guid agentId, bool confirmed) =>
        client.PostAsJsonAsync(
            AgentApi.Route(ApiRoutes.Agents.PullRequest, agentId),
            new CreatePullRequestRequest("Build PR feature", "Tested by Laneforge", confirmed),
            LaneforgeJsonContext.Default.CreatePullRequestRequest,
            Token);

    private sealed class FakePullRequestProcessRunner(string gitHubCli, bool dirty = false) : IPullRequestProcessRunner
    {
        public List<Invocation> Invocations { get; } = [];

        public Task<PullRequestProcessResult> RunAsync(
            string executable,
            string workingDirectory,
            IReadOnlyList<string> arguments,
            CancellationToken cancellationToken)
        {
            Invocations.Add(new Invocation(executable, [.. arguments]));
            if (executable is not "git" && executable != gitHubCli)
            {
                return Task.FromResult(new PullRequestProcessResult(false, -1, string.Empty, string.Empty));
            }

            var tool = executable == gitHubCli ? "gh" : executable;
            var output = (tool, arguments) switch
            {
                ("git", ["status", "--porcelain"]) => dirty ? " M file.txt\n" : string.Empty,
                ("git", ["branch", "--show-current"]) => $"lf/{System.IO.Path.GetFileName(workingDirectory)}\n",
                ("git", ["rev-list", "--count", _]) => "1\n",
                ("git", ["remote", "get-url", "origin"]) => "git@github.com:laneforge-dev/laneforge.git\n",
                ("git", ["rev-parse", "--verify", _]) => "0123456789abcdef\n",
                ("gh", ["--version"]) => "gh version 2.0\n",
                ("gh", ["pr", "create", ..]) => "https://github.com/laneforge-dev/laneforge/pull/42\n",
                _ => string.Empty
            };
            return Task.FromResult(new PullRequestProcessResult(true, 0, output, string.Empty));
        }
    }

    private sealed record Invocation(string Executable, IReadOnlyList<string> Arguments);
}
