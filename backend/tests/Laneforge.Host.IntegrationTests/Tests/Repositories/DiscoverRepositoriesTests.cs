using Laneforge.Contracts.Features.Repositories.Endpoints.DiscoverRepositories;

namespace Laneforge.Host.IntegrationTests.Tests.Repositories;

public sealed class DiscoverRepositoriesTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DiscoverRepositories_Should_ListRepositoriesAndFlagRegisteredOnes()
    {
        using var registeredRepository = GitTestRepository.Create();
        using var otherRepository = GitTestRepository.Create("trunk");
        var scanRoot = Path.Combine(registeredRepository.RootPath, "scan");
        Directory.CreateDirectory(scanRoot);
        var registeredPath = Path.Combine(scanRoot, "registered");
        var otherPath = Path.Combine(scanRoot, "group", "other");
        registeredRepository.Git(null, "clone", "--quiet", registeredRepository.Path, registeredPath);
        otherRepository.Git(null, "clone", "--quiet", otherRepository.Path, otherPath);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, registeredPath, Token);

        var response = await DiscoverAsync(server, scanRoot);

        response.Path.Should().Be(scanRoot);
        response.MaxDepth.Should().Be(3);
        response.Repositories.Select(repository => (repository.Name, repository.RelativePath, repository.Branch, repository.BaseBranch, repository.RepositoryId))
            .Should().Equal(
                ("other", Path.Combine("group", "other"), "trunk", "trunk", null),
                ("registered", "registered", "main", "main", registered.Id));
        response.Repositories.Should().OnlyContain(repository => repository.LastCommitAt != null);
        response.Repositories[1].Path.Should().Be(registered.Path);
    }

    [Fact]
    public async Task DiscoverRepositories_Should_ReturnEmptyList_When_FolderHasNoRepositories()
    {
        var folder = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "notes"));
        try
        {
            await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

            var body = await server.Client.GetStringAsync(Route(folder), Token);

            body.Should().Contain("\"repositories\":[]");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task DiscoverRepositories_Should_Return400WithValidationErrors_When_PathIsRelative()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.GetAsync(Route("relative/path"), Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await ProblemResponse.ReadAsync(response, Token);
        problem.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        problem.ErrorFields.Should().BeEquivalentTo("Path");
    }

    [Fact]
    public async Task DiscoverRepositories_Should_Return400WithPathNotFound_When_FolderDoesNotExist()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var missing = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

        using var response = await server.Client.GetAsync(Route(missing), Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryPathNotFound);
    }

    private static string Route(string path) => $"{ApiRoutes.Repositories.Discover}?path={Uri.EscapeDataString(path)}";

    private static async Task<DiscoverRepositoriesResponse> DiscoverAsync(HostTestServer server, string path) =>
        (await server.Client.GetFromJsonAsync(Route(path), LaneforgeJsonContext.Default.DiscoverRepositoriesResponse, Token))!;
}
