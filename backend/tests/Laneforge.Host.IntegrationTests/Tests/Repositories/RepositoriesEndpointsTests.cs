using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;

namespace Laneforge.Host.IntegrationTests.Tests.Repositories;

public sealed class RepositoriesEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RegisterRepository_Should_Return201AndResolveMainWorktree_When_PathIsLinkedWorktree()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await PostAsync(server, new RegisterRepositoryRequest(lanePath));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var registered = await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.RegisterRepositoryResponse, Token);
        registered!.Path.Should().Be(repository.Path);
        registered.Name.Should().Be("repo");
        registered.BaseBranch.Should().Be("main");
        response.Headers.Location!.OriginalString.Should().Be($"/api/repos/{registered.Id}");
    }

    [Fact]
    public async Task RegisterRepository_Should_Return200WithSameId_When_RepositoryIsAlreadyRegistered()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var first = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await PostAsync(server, new RegisterRepositoryRequest(Path.Combine(repository.Path, "src")));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var second = await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.RegisterRepositoryResponse, Token);
        second!.Id.Should().Be(first.Id);
    }

    [Fact]
    public async Task RegisterRepository_Should_Return400WithValidationErrors_When_PathIsRelative()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await PostAsync(server, new RegisterRepositoryRequest("relative/path", " "));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await ProblemResponse.ReadAsync(response, Token);
        problem.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        problem.ErrorFields.Should().BeEquivalentTo("Path", "BaseBranch");
    }

    [Fact]
    public async Task RegisterRepository_Should_Return400WithPathNotFound_When_FolderDoesNotExist()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var missing = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

        using var response = await PostAsync(server, new RegisterRepositoryRequest(missing));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryPathNotFound);
    }

    [Fact]
    public async Task RegisterRepository_Should_Return400WithNotGitRepository_When_FolderIsNotGit()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var folder = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        try
        {
            using var response = await PostAsync(server, new RegisterRepositoryRequest(folder));

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryNotGit);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task RegisterRepository_Should_Return400WithBaseBranchNotFound_When_BaseBranchDoesNotExist()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await PostAsync(server, new RegisterRepositoryRequest(repository.Path, "develop"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryBaseBranchNotFound);
    }

    [Fact]
    public async Task RegisterRepository_Should_UseMaster_When_MainDoesNotExist()
    {
        using var repository = GitTestRepository.Create("master");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        registered.BaseBranch.Should().Be("master");
    }

    [Fact]
    public async Task RegisterRepository_Should_UseCurrentBranch_When_MainAndMasterDoNotExist()
    {
        using var repository = GitTestRepository.Create("trunk");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        registered.BaseBranch.Should().Be("trunk");
    }

    [Fact]
    public async Task GetRepositories_Should_ListRegisteredRepositories_When_RepositoriesExist()
    {
        using var first = GitTestRepository.Create();
        using var second = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var firstRegistered = await HostApi.RegisterAsync(server.Client, first.Path, Token);
        var secondRegistered = await HostApi.RegisterAsync(server.Client, second.Path, Token);

        var repositories = await server.Client.GetFromJsonAsync(
            ApiRoutes.Repositories.Collection,
            LaneforgeJsonContext.Default.IReadOnlyListGetRepositoriesResponse,
            Token);

        repositories!.Select(repository => repository.Id)
            .Should().BeEquivalentTo([firstRegistered.Id, secondRegistered.Id]);
    }

    [Fact]
    public async Task GetRepositories_Should_ReturnEmptyList_When_NothingIsRegistered()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        var body = await server.Client.GetStringAsync(ApiRoutes.Repositories.Collection, Token);

        body.Should().Be("[]");
    }

    [Fact]
    public async Task RemoveRepository_Should_Return204AndRemoveIt_When_RepositoryExists()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.DeleteAsync(HostApi.Route(ApiRoutes.Repositories.ById, registered.Id), Token);
        using var radar = await server.Client.GetAsync(HostApi.Route(ApiRoutes.Repositories.Radar, registered.Id), Token);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        radar.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RemoveRepository_Should_Return404WithNotFound_When_RepositoryDoesNotExist()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.DeleteAsync(HostApi.Route(ApiRoutes.Repositories.ById, Guid.NewGuid()), Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryNotFound);
    }

    private static Task<HttpResponseMessage> PostAsync(HostTestServer server, RegisterRepositoryRequest request) =>
        server.Client.PostAsJsonAsync(
            ApiRoutes.Repositories.Collection,
            request,
            LaneforgeJsonContext.Default.RegisterRepositoryRequest,
            Token);
}
