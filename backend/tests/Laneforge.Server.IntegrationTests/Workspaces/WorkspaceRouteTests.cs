using System.Net;
using System.Net.Http.Json;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.GitHub;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Files;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Workspaces;

public sealed class WorkspaceRouteTests : IAsyncLifetime
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-routes-" + Guid.NewGuid().ToString("N"));
    private readonly FakeGit _git;
    private readonly FakeGitHub _gitHub = new();
    private readonly ServerHarness _server;

    public WorkspaceRouteTests()
    {
        Directory.CreateDirectory(RepositoryPath);
        _git = new FakeGit().WithRepository(RepositoryPath);
        _server = new ServerHarness(AppHarness.Create()
            .WithGit(_git)
            .WithGitHub(_gitHub)
            .WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "false"));
    }

    private string RepositoryPath => Path.Combine(_root, "repo");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    [Fact]
    public async Task Every_repository_route_reaches_its_handler()
    {
        var repository = await RegisterAsync();
        var lane = await CreateLaneAsync(repository.Id, "feature");
        var merged = await CreateLaneAsync(repository.Id, "merged");
        var fresh = Path.Combine(_root, "fresh");
        Directory.CreateDirectory(fresh);
        Directory.CreateDirectory(Path.Combine(lane.WorktreePath!, "src"));
        await File.WriteAllTextAsync(Path.Combine(lane.WorktreePath!, "src", "app.cs"), "class App {}", Token);
        var sha = new string('a', 40);

        var expectations = new List<RouteExpectation>
        {
            new(HttpMethod.Get, ApiRoutes.Repositories.Collection, null, HttpStatusCode.OK),
            new(HttpMethod.Post, ApiRoutes.Repositories.Collection, JsonContent.Create(new RegisterRepositoryRequest(RepositoryPath), ContractsJsonContext.Default.RegisterRepositoryRequest), HttpStatusCode.OK),
            new(HttpMethod.Post, ApiRoutes.Repositories.Initialize, JsonContent.Create(new InitializeRepositoryRequest(fresh), ContractsJsonContext.Default.InitializeRepositoryRequest), HttpStatusCode.Created),
            new(HttpMethod.Get, ApiRoutes.Repositories.Discover + "?path=" + Uri.EscapeDataString(_root), null, HttpStatusCode.OK),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.Lanes, repository.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.Branches, repository.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.Radar, repository.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneArchive, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneUnarchive, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.LaneDiff, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.LaneFile, repository.Id, lane.Id) + "?path=src/app.cs", null, HttpStatusCode.OK),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.LaneHistory, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.LaneCommitFile, repository.Id, lane.Id).Replace("{sha}", sha, StringComparison.Ordinal) + "?path=src/app.cs", null, HttpStatusCode.NotFound),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.LaneStashFile, repository.Id, lane.Id).Replace("{sha}", sha, StringComparison.Ordinal) + "?path=src/app.cs", null, HttpStatusCode.NotFound),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.LaneGit, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneGitCommit, repository.Id, lane.Id), JsonContent.Create(new CommitLaneChangesRequest("Fix", ["src/app.cs"]), ContractsJsonContext.Default.CommitLaneChangesRequest), HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneGitDiscard, repository.Id, lane.Id), JsonContent.Create(new DiscardLaneChangesRequest(["src/app.cs"]), ContractsJsonContext.Default.DiscardLaneChangesRequest), HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneGitPush, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneGitPull, repository.Id, lane.Id), null, HttpStatusCode.Conflict),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneGitUpdate, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneGitMergeAbort, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneGitMergeLocally, repository.Id, merged.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.LanePullRequest, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LanePullRequest, repository.Id, lane.Id), JsonContent.Create(new CreatePullRequestRequest("Feature", "", false), ContractsJsonContext.Default.CreatePullRequestRequest), HttpStatusCode.BadRequest),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LanePullRequestMerge, repository.Id, lane.Id), JsonContent.Create(new MergePullRequestRequest(PullRequestMergeMethodContract.Squash, false), ContractsJsonContext.Default.MergePullRequestRequest), HttpStatusCode.NotFound),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneOpenInEditor, repository.Id, lane.Id), JsonContent.Create(new OpenLaneInEditorRequest("../outside.txt"), ContractsJsonContext.Default.OpenLaneInEditorRequest), HttpStatusCode.BadRequest),
            new(HttpMethod.Get, Route(ApiRoutes.Repositories.LaneDeletion, repository.Id, lane.Id), null, HttpStatusCode.OK),
            new(HttpMethod.Delete, Route(ApiRoutes.Repositories.LaneDeletion, repository.Id, lane.Id), null, HttpStatusCode.NotFound),
            new(HttpMethod.Post, Route(ApiRoutes.Repositories.LaneDeletion, repository.Id, merged.Id), JsonContent.Create(new RequestLaneDeletionRequest(LaneDeletionMode.WhenIdle, true, false), ContractsJsonContext.Default.RequestLaneDeletionRequest), HttpStatusCode.OK),
            new(HttpMethod.Get, ApiRoutes.Settings.Editors, null, HttpStatusCode.OK),
            new(HttpMethod.Delete, Route(ApiRoutes.Repositories.ById, repository.Id), null, HttpStatusCode.NoContent)
        };

        var mismatches = new List<string>();
        foreach (var expectation in expectations)
        {
            using var request = new HttpRequestMessage(expectation.Method, expectation.Path) { Content = expectation.Body };
            using var response = await _server.Ui.SendAsync(request, Token);
            if (response.StatusCode != expectation.Status)
            {
                var body = await response.Content.ReadAsStringAsync(Token);
                mismatches.Add($"{expectation.Method} {expectation.Path}: expected {(int)expectation.Status}, got {(int)response.StatusCode} {body}");
            }
        }

        mismatches.Should().BeEmpty();
    }

    [Theory]
    [InlineData("GET", "/api/repos/not-a-guid/lanes")]
    [InlineData("GET", "/api/repos/not-a-guid/radar")]
    [InlineData("DELETE", "/api/repos/not-a-guid")]
    [InlineData("GET", "/api/repos/00000000-0000-0000-0000-000000000001/lanes/not-a-guid/git")]
    [InlineData("POST", "/api/repos/00000000-0000-0000-0000-000000000001/lanes/not-a-guid/archive")]
    public async Task Ids_that_are_not_guids_are_bad_requests(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await _server.Ui.SendAsync(request, Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task The_removed_merge_continue_route_is_gone()
    {
        var path = Route($"{ApiRoutes.Repositories.LaneGit}/merge/continue", Guid.NewGuid(), Guid.NewGuid());

        using var response = await _server.Ui.SendAsync(new HttpRequestMessage(HttpMethod.Post, path), Token);

        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task An_unavailable_github_is_a_503_problem()
    {
        var repository = await RegisterAsync();
        var lane = await CreateLaneAsync(repository.Id, "feature");
        _git.State.Statuses[lane.WorktreePath!] = new Git.Models.Status.GitStatus("lf/feature", null, null, null, null, [], Git.Models.Status.GitOperationKind.None, [], false, []);
        _git.State.Divergences[lane.WorktreePath!] = new Git.Models.Status.GitDivergence(0, 1);
        _gitHub.Access = new GitHubAccess(GitHubAvailability.SignedOut, "gh", "2.60.0", "Run gh auth login.");

        using var response = await _server.Ui.Http.PostAsJsonAsync(Route(ApiRoutes.Repositories.LanePullRequest, repository.Id, lane.Id),
            new CreatePullRequestRequest("Feature", "", true), ContractsJsonContext.Default.CreatePullRequestRequest, Token);

        response.Should().BeProblem(HttpStatusCode.ServiceUnavailable, "GitHub.Unavailable");
    }

    [Fact]
    public async Task A_deferred_lane_finish_is_a_503_problem()
    {
        var repository = await RegisterAsync();
        _git.FailFinalize(new InvalidOperationException("finalize failed"));

        using var response = await _server.Ui.Http.PostAsJsonAsync(Route(ApiRoutes.Repositories.Lanes, repository.Id), new CreateLaneRequest("feature"), ContractsJsonContext.Default.CreateLaneRequest, Token);

        response.Should().BeProblem(HttpStatusCode.ServiceUnavailable, ErrorCodes.OperationPending);
        _git.FailFinalize(null);
    }

    [Fact]
    public async Task A_git_failure_is_a_502_problem()
    {
        var repository = await RegisterAsync();
        var lane = await CreateLaneAsync(repository.Id, "feature");
        _git.FailNext(GitCommand.RevParse, new GitCommandException(GitCommand.RevParse, 128, "fatal: bad object"));

        using var response = await _server.Ui.GetAsync(Route(ApiRoutes.Repositories.LaneFile, repository.Id, lane.Id) + "?path=src/app.cs&uncommittedOnly=true", Token);

        response.Should().BeProblem(HttpStatusCode.BadGateway, "Git.CommandFailed");
    }

    private async Task<RepositoryContract> RegisterAsync()
    {
        using var response = await _server.Ui.Http.PostAsJsonAsync(ApiRoutes.Repositories.Collection, new RegisterRepositoryRequest(RepositoryPath), ContractsJsonContext.Default.RegisterRepositoryRequest, Token);
        return (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.RepositoryContract, Token))!;
    }

    private async Task<LaneContract> CreateLaneAsync(Guid repositoryId, string name)
    {
        using var response = await _server.Ui.Http.PostAsJsonAsync(Route(ApiRoutes.Repositories.Lanes, repositoryId), new CreateLaneRequest(name), ContractsJsonContext.Default.CreateLaneRequest, Token);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var lane = (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.LaneContract, Token))!;
        Directory.CreateDirectory(lane.WorktreePath!);
        return lane;
    }

    private static string Route(string template, Guid repositoryId, Guid? laneId = null)
    {
        var route = template.Replace("{repositoryId}", repositoryId.ToString(), StringComparison.Ordinal);
        return laneId is { } id ? route.Replace("{laneId}", id.ToString(), StringComparison.Ordinal) : route;
    }
}
