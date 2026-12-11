using Laneforge.Contracts.Features.LaneDeletions.Endpoints.DeleteLane;
using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Radar.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Host.IntegrationTests.Tests.Radar;

public sealed class RadarEndpointsTests
{
    private static readonly DeleteLaneRequest RemoveWorktree = new(true, false, false);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetRadar_Should_ReportOverlap_When_TwoLanesChangeSameFile()
    {
        using var repository = GitTestRepository.Create();
        var firstLane = repository.AddWorktree("first", "lf/first");
        var secondLane = repository.AddWorktree("second", "lf/second");
        repository.WriteFile("src/App.cs", "class App { int First; }\n", firstLane);
        repository.CommitAll("First", firstLane);
        repository.WriteFile("src/App.cs", "class App { int Second; }\n", secondLane);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var radar = await server.Client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Radar, registered.Id),
            LaneforgeJsonContext.Default.RadarSnapshotContract,
            Token);

        radar!.Error.Should().BeNull();
        radar.RepositoryId.Should().Be(registered.Id);
        radar.Overlaps.Should().ContainSingle().Which.Path.Should().Be("src/App.cs");
        radar.Overlaps[0].Lanes.Select(lane => (lane.LaneName, lane.Committed, lane.Uncommitted))
            .Should().Equal(("lf/first", true, false), ("lf/second", false, true));
    }

    [Fact]
    public async Task GetRadar_Should_SerializeEnumsAsStringsInCamelCase_When_SnapshotIsReturned()
    {
        using var repository = GitTestRepository.Create();
        var lane = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("new.txt", "new\n", lane);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var body = await server.Client.GetStringAsync(HostApi.Route(ApiRoutes.Repositories.Radar, registered.Id), Token);

        body.Should().Contain("\"repositoryId\":")
            .And.Contain("\"kind\":\"Worktree\"")
            .And.Contain("\"changeKind\":\"Added\"")
            .And.Contain("\"changedFiles\":[");
    }

    [Fact]
    public async Task GetRadar_Should_Return404WithNotFound_When_RepositoryIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.GetAsync(HostApi.Route(ApiRoutes.Repositories.Radar, Guid.NewGuid()), Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryNotFound);
    }

    [Fact]
    public async Task GetLanes_Should_ReturnLanesWithChangedFiles_When_RepositoryHasWorktrees()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("docs/a.md", "a\n", lanePath);
        repository.CommitAll("Docs", lanePath);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var lanes = await server.Client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Lanes, registered.Id),
            LaneforgeJsonContext.Default.IReadOnlyListLaneContract,
            Token);

        var lane = lanes.Should().ContainSingle().Which;
        lane.Id.Should().Be("branch:lf/lane");
        lane.Kind.Should().Be(LaneKindContract.Worktree);
        lane.WorktreePath.Should().Be(lanePath);
        lane.AheadBy.Should().Be(1);
        lane.ChangedFiles.Should().Equal(new ChangedFileContract("docs/a.md", FileChangeKindContract.Added, true, false, 1, 0));
    }

    [Fact]
    public async Task GetLaneDiff_Should_ReturnPatchAndFiles_When_LaneIdIsUrlEncoded()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int Lane; }\n", lanePath);
        repository.CommitAll("Lane", lanePath);
        repository.WriteFile("scratch.txt", "draft\n", lanePath);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var diff = await server.Client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneDiff, registered.Id, "branch:lf/lane"),
            LaneforgeJsonContext.Default.GetLaneDiffResponse,
            Token);

        diff!.LaneId.Should().Be("branch:lf/lane");
        diff.BaseBranch.Should().Be("main");
        diff.MergeBaseCommit.Should().HaveLength(40);
        diff.ChangedFiles.Select(file => file.Path).Should().Equal("scratch.txt", "src/App.cs");
    }

    [Fact]
    public async Task GetLaneDiff_Should_FindLaneByName_When_NameIsGiven()
    {
        using var repository = GitTestRepository.Create();
        repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneDiff, registered.Id, "lf/lane"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteLane_Should_DeleteWorktreeAndBranch_When_RemoveWorktreeIsTrue()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, "branch:lf/lane", RemoveWorktree, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        Directory.Exists(lanePath).Should().BeFalse();
        var lanes = await server.Client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Lanes, registered.Id),
            LaneforgeJsonContext.Default.IReadOnlyListLaneContract,
            Token);
        lanes.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteLane_Should_StopWatchingLaneBeforeRemovingWorktree_When_LaneIsWatched()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("watched.txt", "content\n", lanePath);
        var recorder = new RecordingWorktreeManager();
        await using var server = await HostTestServer.StartAsync(
            configureServices: services =>
            {
                services.RemoveAll<IGitWorktreeManager>();
                services.AddSingleton<IGitWorktreeManager>(provider => recorder.Attach(
                    ActivatorUtilities.CreateInstance<GitWorktreeManager>(provider),
                    provider.GetRequiredService<RadarWorktreeWatcher>()));
            },
            cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        recorder.RepositoryId = registered.Id;
        await server.Client.GetStringAsync(HostApi.Route(ApiRoutes.Repositories.Radar, registered.Id), Token);

        using var response = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, "branch:lf/lane", RemoveWorktree, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        Directory.Exists(lanePath).Should().BeFalse();
        var watchedAtRemoval = recorder.WatchedPathsAtRemoval.Should().ContainSingle().Subject;
        watchedAtRemoval.Should().Contain(repository.Path).And.NotContain(lanePath);
    }

    [Fact]
    public async Task DeleteLane_Should_KeepWorktree_When_RemoveWorktreeIsFalse()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await LaneDeletionApi.PostDeleteAsync(
            server.Client,
            registered.Id,
            "branch:lf/lane",
            new DeleteLaneRequest(false, false, false),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        Directory.Exists(lanePath).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteLane_Should_Return404WithLaneNotFound_When_LaneDoesNotExist()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, "branch:missing", RemoveWorktree, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneNotFound);
    }

    [Fact]
    public async Task GetLaneDiff_Should_Return404WithLaneNotFound_When_LaneDoesNotExist()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneDiff, registered.Id, "branch:missing"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneNotFound);
    }

    private sealed class RecordingWorktreeManager : IGitWorktreeManager
    {
        private IGitWorktreeManager _inner = null!;
        private RadarWorktreeWatcher _watcher = null!;

        public Guid RepositoryId { get; set; }

        public List<IReadOnlyCollection<string>> WatchedPathsAtRemoval { get; } = [];

        public RecordingWorktreeManager Attach(IGitWorktreeManager innerManager, RadarWorktreeWatcher radarWatcher)
        {
            _inner = innerManager;
            _watcher = radarWatcher;
            return this;
        }

        public Task<string> CreateAsync(
            string repositoryPath,
            string worktreePath,
            string branch,
            string startPoint,
            CancellationToken cancellationToken) =>
            _inner.CreateAsync(repositoryPath, worktreePath, branch, startPoint, cancellationToken);

        public Task RemoveAsync(string repositoryPath, string worktreePath, bool force, CancellationToken cancellationToken)
        {
            WatchedPathsAtRemoval.Add(_watcher.GetWatchedPaths(RepositoryId));
            return _inner.RemoveAsync(repositoryPath, worktreePath, force, cancellationToken);
        }

        public Task DeleteBranchAsync(string repositoryPath, string branch, bool force, CancellationToken cancellationToken) =>
            _inner.DeleteBranchAsync(repositoryPath, branch, force, cancellationToken);

        public Task PruneAsync(string repositoryPath, CancellationToken cancellationToken) =>
            _inner.PruneAsync(repositoryPath, cancellationToken);
    }
}
