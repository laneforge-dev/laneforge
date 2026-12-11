using Laneforge.Contracts.Features.Radar.Endpoints.CreateLane;

namespace Laneforge.Host.IntegrationTests.Tests.Radar;

public sealed class CreateLaneEndpointTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> PostCreateAsync(HttpClient client, Guid repositoryId, CreateLaneRequest request) =>
        client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Lanes, repositoryId),
            request,
            LaneforgeJsonContext.Default.CreateLaneRequest,
            Token);

    private static async Task<IReadOnlyList<LaneContract>> GetLanesAsync(HttpClient client, Guid repositoryId) =>
        (await client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Lanes, repositoryId),
            LaneforgeJsonContext.Default.IReadOnlyListLaneContract,
            Token))!;

    [Fact]
    public async Task CreateLane_Should_CreateBranchAndWorktreeWithoutAgent_When_RequestIsValid()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await PostCreateAsync(server.Client, registered.Id, new CreateLaneRequest("empty-lane"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var lane = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneContract, Token))!;
        lane.Id.Should().Be("branch:lf/empty-lane");
        lane.Branch.Should().Be("lf/empty-lane");
        lane.IsMainWorktree.Should().BeFalse();
        lane.ChangedFiles.Should().BeEmpty();
        Directory.Exists(lane.WorktreePath).Should().BeTrue();
        repository.Git(lane.WorktreePath!, "rev-parse", "--abbrev-ref", "HEAD").Trim().Should().Be("lf/empty-lane");
        (await GetLanesAsync(server.Client, registered.Id)).Should().ContainSingle(candidate => candidate.Id == "branch:lf/empty-lane");
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task CreateLane_Should_StartFromGivenBaseBranch_When_BaseBranchIsGiven()
    {
        using var repository = GitTestRepository.Create();
        repository.Git(repository.Path, "branch", "release");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await PostCreateAsync(server.Client, registered.Id, new CreateLaneRequest("from-release", "release"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var lane = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneContract, Token))!;
        repository.Git(lane.WorktreePath!, "rev-parse", "HEAD").Trim()
            .Should().Be(repository.Git(repository.Path, "rev-parse", "release").Trim());
    }

    [Fact]
    public async Task EmptyLane_Should_ArchiveAndUnarchiveWithoutAnAgent()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using var created = await PostCreateAsync(server.Client, registered.Id, new CreateLaneRequest("empty-lane"));
        created.EnsureSuccessStatusCode();
        const string laneId = "branch:lf/empty-lane";

        using var archived = await server.Client.PostAsync(HostApi.Route(ApiRoutes.Repositories.LaneArchive, registered.Id, laneId), null, Token);
        archived.EnsureSuccessStatusCode();
        var archivedLane = (await archived.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneContract, Token))!;

        archivedLane.ArchivedAt.Should().NotBeNull();
        (await GetLanesAsync(server.Client, registered.Id)).Should().ContainSingle().Which.ArchivedAt.Should().NotBeNull();

        using var restored = await server.Client.PostAsync(HostApi.Route(ApiRoutes.Repositories.LaneUnarchive, registered.Id, laneId), null, Token);
        restored.EnsureSuccessStatusCode();
        var restoredLane = (await restored.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneContract, Token))!;
        restoredLane.ArchivedAt.Should().BeNull();
    }

    [Fact]
    public async Task CreateLane_Should_Return400AndCreateNothing_When_NameIsInvalid()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await PostCreateAsync(server.Client, registered.Id, new CreateLaneRequest("Not Valid"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await ProblemResponse.ReadAsync(response, Token);
        problem.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        repository.Git(repository.Path, "branch", "--list", "lf/*").Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task CreateLane_Should_Return409AndKeepExistingLane_When_NameIsTaken()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using var first = await PostCreateAsync(server.Client, registered.Id, new CreateLaneRequest("taken"));
        first.StatusCode.Should().Be(HttpStatusCode.Created);
        var worktreesBefore = repository.Git(repository.Path, "worktree", "list");

        using var response = await PostCreateAsync(server.Client, registered.Id, new CreateLaneRequest("taken"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneAlreadyExists);
        repository.Git(repository.Path, "worktree", "list").Should().Be(worktreesBefore);
    }

    [Fact]
    public async Task CreateLane_Should_Return400AndCreateNothing_When_BaseBranchIsUnknown()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await PostCreateAsync(server.Client, registered.Id, new CreateLaneRequest("orphan", "missing"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryBaseBranchNotFound);
        repository.Git(repository.Path, "branch", "--list", "lf/*").Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task CreateLane_Should_Return404_When_RepositoryIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await PostCreateAsync(server.Client, Guid.NewGuid(), new CreateLaneRequest("lane"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryNotFound);
    }
}
