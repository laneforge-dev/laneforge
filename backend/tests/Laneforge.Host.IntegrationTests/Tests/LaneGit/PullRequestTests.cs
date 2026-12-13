using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Contracts.Features.LaneGit.Endpoints.CreatePullRequest;
using Laneforge.Contracts.Features.LaneGit.Endpoints.MergePullRequest;
using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Git;
using Laneforge.Core.Git.Models;
using Laneforge.Host.Abstraction.PullRequests;
using Laneforge.Host.Features.LaneGit.Models;
using Laneforge.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Host.IntegrationTests.Tests.LaneGit;

public sealed class PullRequestTests
{
    private const string OpenPullRequest =
        """
        {"data":{"repository":{"pullRequests":{"nodes":[{"number":42,"title":"Build PR feature","url":"https://github.com/laneforge-dev/laneforge/pull/42","state":"OPEN","isDraft":true,"reviewDecision":"APPROVED","mergeable":"MERGEABLE","commits":{"nodes":[{"commit":{"statusCheckRollup":{"state":"FAILURE"}}}]}}]}}}}
        """;

    private const string MergedPullRequest =
        """
        {"data":{"repository":{"pullRequests":{"nodes":[{"number":43,"title":"Squash","url":"https://github.com/laneforge-dev/laneforge/pull/43","state":"MERGED","isDraft":false,"reviewDecision":"APPROVED","mergeable":"UNKNOWN","commits":{"nodes":[]}}]}}}}
        """;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreatePullRequest_Should_RequireConfirmation_ThenPushAndCreateDraftWithConfiguredGitHubCli()
    {
        using var repository = GitTestRepository.Create();
        var gitHubCli = FakeAgentExecutables.GitHubCli;
        var runner = new FakePullRequestProcessRunner(gitHubCli);
        await using var server = await StartAsync(runner, gitHubCli);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "pr-test", Token);
        runner.Git.Invocations.Clear();

        using var denied = await PostAsync(server.Client, registered.Id, lane.Id, false);

        denied.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(denied, Token)).ErrorCode.Should().Be(ErrorCodes.PullRequestConfirmationRequired);
        runner.Invocations.Should().BeEmpty();

        using var created = await PostAsync(server.Client, registered.Id, lane.Id, true);
        var response = await created.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.CreatePullRequestResponse, Token);

        created.StatusCode.Should().Be(HttpStatusCode.OK);
        response!.Url.Should().Be("https://github.com/laneforge-dev/laneforge/pull/42");
        runner.Git.Invocations.Select(invocation => $"git {string.Join(' ', invocation.Arguments)}")
            .Should().ContainInOrder(
                "git status --porcelain",
                "git branch --show-current",
                "git rev-list --count main..HEAD",
                "git config --get remote.origin.url",
                "git rev-parse --verify refs/remotes/origin/main",
                "git push --set-upstream origin lf/pr-test");
        runner.Invocations.Select(invocation => $"{invocation.Executable} {string.Join(' ', invocation.Arguments)}")
            .Should().ContainInOrder(
                $"{gitHubCli} --version",
                $"{gitHubCli} auth status",
                $"{gitHubCli} pr create --base main --head lf/pr-test --title Build PR feature --body Tested by Laneforge --draft");
        runner.Invocations.Should().OnlyContain(invocation => invocation.Executable == gitHubCli);
    }

    [Fact]
    public async Task CreatePullRequest_Should_NotPush_WhenWorkingTreeIsDirty()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgentExecutables.GitHubCli, dirty: true);
        await using var server = await StartAsync(runner, FakeAgentExecutables.GitHubCli);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "dirty-pr", Token);
        runner.Git.Invocations.Clear();

        using var response = await PostAsync(server.Client, registered.Id, lane.Id, true);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.PullRequestWorkingTreeDirty);
        runner.Git.Invocations.Should().ContainSingle(invocation =>
            invocation.Arguments.SequenceEqual(new[] { "status", "--porcelain" }));
        runner.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task CreatePullRequest_Should_FailWithoutPushing_WhenGitHubCliCannotBeResolved()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgentExecutables.GitHubCli);
        await using var server = await StartAsync(runner, "/nonexistent/gh");
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "no-gh", Token);
        runner.Git.Invocations.Clear();

        using var response = await PostAsync(server.Client, registered.Id, lane.Id, true);

        response.StatusCode.Should().Be(HttpStatusCode.FailedDependency);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.PullRequestGitHubCliUnavailable);
        runner.Invocations.Should().BeEmpty();
        runner.Git.Invocations.Should().NotContain(invocation => invocation.Arguments.Contains("push"));
    }

    [Fact]
    public async Task GetPullRequest_Should_ReportStateChecksAndReview()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgentExecutables.GitHubCli, pullRequestJson: OpenPullRequest);
        await using var server = await StartAsync(runner, FakeAgentExecutables.GitHubCli);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "status-pr", Token);

        var status = await GetStatusAsync(server.Client, registered.Id, lane.Id);

        status.GitHub.Should().Be(GitHubAvailabilityContract.Available);
        status.PullRequest.Should().Be(new LanePullRequestContract(
            42,
            "Build PR feature",
            "https://github.com/laneforge-dev/laneforge/pull/42",
            PullRequestStateContract.Open,
            true,
            PullRequestChecksContract.Failing,
            PullRequestReviewContract.Approved,
            true));
        runner.Invocations.Should().Contain(invocation =>
            invocation.Arguments.Count > 2 && invocation.Arguments[0] == "api" && invocation.Arguments[1] == "graphql"
            && invocation.Arguments.Contains("head=lf/status-pr"));
    }

    [Fact]
    public async Task GetPullRequest_Should_CountASquashMergedLaneAsMerged_InCosts()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgentExecutables.GitHubCli, pullRequestJson: MergedPullRequest);
        await using var server = await StartAsync(runner, FakeAgentExecutables.GitHubCli);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var agent = await AgentApi.StartAsync(server.Client, registered.Id, "squashed", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, agent.Id, list => AgentApi.IdleCount(list) == 1, Token);
        repository.WriteFile("squashed.txt", "one", agent.Cwd);
        repository.CommitAll("First step", agent.Cwd);
        repository.WriteFile("squashed.txt", "two", agent.Cwd);
        repository.CommitAll("Second step", agent.Cwd);
        repository.Git(null, "merge", "--squash", "lf/squashed");
        repository.Git(null, "commit", "--quiet", "--message", "Squashed lane");

        (await GetCostsAsync(server.Client)).Lanes.Single(bucket => bucket.Label == "squashed").Yield
            .Should().Be(LaneYieldContract.Ambiguous);

        var status = await GetStatusAsync(server.Client, registered.Id, "branch:lf/squashed");

        status.PullRequest!.State.Should().Be(PullRequestStateContract.Merged);
        (await GetCostsAsync(server.Client)).Lanes.Single(bucket => bucket.Label == "squashed").Yield
            .Should().Be(LaneYieldContract.Productive);
    }

    [Fact]
    public async Task GetPullRequest_Should_ReportTheFix_When_GitHubCliIsSignedOut()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgentExecutables.GitHubCli, signedIn: false);
        await using var server = await StartAsync(runner, FakeAgentExecutables.GitHubCli);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "signed-out", Token);

        var status = await GetStatusAsync(server.Client, registered.Id, lane.Id);

        status.GitHub.Should().Be(GitHubAvailabilityContract.SignedOut);
        status.Message.Should().Contain("gh auth login");
        status.PullRequest.Should().BeNull();
    }

    [Fact]
    public async Task GetPullRequest_Should_ReportMissingGitHubRemote()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgentExecutables.GitHubCli, remote: "git@gitlab.com:team/app.git");
        await using var server = await StartAsync(runner, FakeAgentExecutables.GitHubCli);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "gitlab", Token);
        runner.Git.Invocations.Clear();

        var status = await GetStatusAsync(server.Client, registered.Id, lane.Id);

        status.GitHub.Should().Be(GitHubAvailabilityContract.NoGitHubRemote);
        runner.Invocations.Should().BeEmpty();
        runner.Git.Invocations.Should().ContainSingle(invocation =>
            invocation.Arguments.SequenceEqual(new[] { "config", "--get", "remote.origin.url" }));
    }

    [Fact]
    public async Task MergePullRequest_Should_MergeWithMethodAndDeleteRemoteBranch()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgentExecutables.GitHubCli, pullRequestJson: OpenPullRequest);
        await using var server = await StartAsync(runner, FakeAgentExecutables.GitHubCli);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "merge-pr", Token);
        runner.Git.Invocations.Clear();

        using var response = await server.Client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LanePullRequestMerge, registered.Id, lane.Id),
            new MergePullRequestRequest(PullRequestMergeMethodContract.Squash, true),
            LaneforgeJsonContext.Default.MergePullRequestRequest,
            Token);

        (await LaneGitApi.ResultAsync(response, Token)).Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        runner.Invocations.Select(invocation => string.Join(' ', invocation.Arguments)).Should()
            .Contain("api --method PUT repos/{owner}/{repo}/pulls/42/merge -f merge_method=squash");
        runner.Git.Invocations.Select(invocation => string.Join(' ', invocation.Arguments)).Should()
            .Contain("push origin --delete lf/merge-pr");
    }

    [Fact]
    public async Task MergePullRequest_Should_Return404_When_NoPullRequestIsOpen()
    {
        using var repository = GitTestRepository.Create();
        var runner = new FakePullRequestProcessRunner(FakeAgentExecutables.GitHubCli);
        await using var server = await StartAsync(runner, FakeAgentExecutables.GitHubCli);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "no-pr", Token);

        using var response = await server.Client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LanePullRequestMerge, registered.Id, lane.Id),
            new MergePullRequestRequest(PullRequestMergeMethodContract.Merge, false),
            LaneforgeJsonContext.Default.MergePullRequestRequest,
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.PullRequestNotFound);
        runner.Invocations.Should().NotContain(invocation => invocation.Arguments.Contains("PUT"));
    }

    private static Task<HostTestServer> StartAsync(FakePullRequestProcessRunner runner, string gitHubCli) =>
        HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["GitHubCliOptions:ExecutablePath"] = gitHubCli },
            configureServices: services =>
            {
                services.RemoveAll<IPullRequestProcessRunner>();
                services.AddSingleton<IPullRequestProcessRunner>(runner);
                services.RemoveAll<IGitCommandRunner>();
                services.AddSingleton<IGitCommandRunner>(provider =>
                    runner.Git.Attach(new IsolatedGitCommandRunner(
                        new GitCommandRunner(provider.GetRequiredService<IGitPlatformProfile>()))));
            },
            cancellationToken: Token);

    private static async Task<CostSummaryContract> GetCostsAsync(HttpClient client) =>
        (await client.GetFromJsonAsync(
            $"{ApiRoutes.Costs.Summary}?tzOffset=0",
            LaneforgeJsonContext.Default.CostSummaryContract,
            Token))!;

    private static async Task<LanePullRequestStatusContract> GetStatusAsync(HttpClient client, Guid repositoryId, string laneId) =>
        (await client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LanePullRequest, repositoryId, laneId),
            LaneforgeJsonContext.Default.LanePullRequestStatusContract,
            Token))!;

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, Guid repositoryId, string laneId, bool confirmed) =>
        client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LanePullRequest, repositoryId, laneId),
            new CreatePullRequestRequest("Build PR feature", "Tested by Laneforge", confirmed, Draft: true),
            LaneforgeJsonContext.Default.CreatePullRequestRequest,
            Token);

    private sealed class FakePullRequestProcessRunner(
        string gitHubCli,
        bool dirty = false,
        bool signedIn = true,
        string remote = "git@github.com:laneforge-dev/laneforge.git",
        string? pullRequestJson = null) : IPullRequestProcessRunner
    {
        private readonly Lock _gate = new();

        public RecordingGitCommandRunner Git { get; } = new(dirty, remote);

        public List<Invocation> Invocations { get; } = [];

        public Task<PullRequestProcessResult> RunAsync(
            string executable,
            string workingDirectory,
            IReadOnlyList<string> arguments,
            CancellationToken cancellationToken)
        {
            lock (_gate)
            {
                Invocations.Add(new Invocation(executable, [.. arguments]));
            }

            if (executable != gitHubCli)
            {
                return Task.FromResult(new PullRequestProcessResult(false, -1, string.Empty, string.Empty));
            }

            if (arguments is ["auth", "status"] && !signedIn)
            {
                return Task.FromResult(new PullRequestProcessResult(true, 1, string.Empty, "You are not logged into any GitHub hosts."));
            }

            var output = arguments switch
            {
                ["--version"] => "gh version 2.0\n",
                ["pr", "create", ..] => "https://github.com/laneforge-dev/laneforge/pull/42\n",
                ["api", "graphql", ..] => pullRequestJson
                                             ?? """{"data":{"repository":{"pullRequests":{"nodes":[]}}}}""",
                ["api", "--method", "PUT", ..] => """{"merged":true}""",
                _ => string.Empty
            };
            return Task.FromResult(new PullRequestProcessResult(true, 0, output, string.Empty));
        }
    }

    private sealed class RecordingGitCommandRunner(bool dirty, string remote) : IGitCommandRunner
    {
        private IGitCommandRunner? _inner;

        public List<Invocation> Invocations { get; } = [];

        public IGitCommandRunner Attach(IGitCommandRunner inner)
        {
            _inner = inner;
            return this;
        }

        public Task<string> RunAsync(
            string workingDirectory,
            IReadOnlyList<string> arguments,
            CancellationToken cancellationToken) =>
            RunAsync(workingDirectory, arguments, [0], cancellationToken);

        public async Task<string> RunAsync(
            string workingDirectory,
            IReadOnlyList<string> arguments,
            IReadOnlyCollection<int> acceptedExitCodes,
            CancellationToken cancellationToken)
        {
            var result = await ExecuteAsync(workingDirectory, arguments, null, cancellationToken);
            if (!acceptedExitCodes.Contains(result.ExitCode))
            {
                throw new GitCommandException(string.Join(' ', arguments), result.ExitCode, result.StandardError);
            }

            return result.StandardOutput;
        }

        public Task<GitCommandResult> ExecuteAsync(
            string workingDirectory,
            IReadOnlyList<string> arguments,
            IReadOnlyDictionary<string, string>? environment,
            CancellationToken cancellationToken)
        {
            Invocations.Add(new Invocation("git", [.. arguments]));
            return arguments switch
            {
                ["status", "--porcelain"] => Task.FromResult(new GitCommandResult(
                    0,
                    dirty ? " M file.txt\n" : string.Empty,
                    string.Empty)),
                ["branch", "--show-current"] => Task.FromResult(new GitCommandResult(
                    0,
                    $"lf/{System.IO.Path.GetFileName(workingDirectory)}\n",
                    string.Empty)),
                ["rev-list", "--count", _] => Task.FromResult(new GitCommandResult(0, "1\n", string.Empty)),
                ["config", "--get", "remote.origin.url"] => Task.FromResult(new GitCommandResult(0, remote + "\n", string.Empty)),
                ["rev-parse", "--verify", _] => Task.FromResult(new GitCommandResult(0, "0123456789abcdef\n", string.Empty)),
                ["push", ..] => Task.FromResult(new GitCommandResult(0, string.Empty, string.Empty)),
                _ => (_inner ?? throw new InvalidOperationException("The Git runner is not attached."))
                    .ExecuteAsync(workingDirectory, arguments, environment, cancellationToken)
            };
        }
    }

    private sealed record Invocation(string Executable, IReadOnlyList<string> Arguments);
}
