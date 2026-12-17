using System.Net;
using System.Net.Http.Json;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Files;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Workspaces;

public sealed class WorkspaceEndpointTests : IAsyncLifetime
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-ws-" + Guid.NewGuid().ToString("N"));
    private readonly ServerHarness _server;

    public WorkspaceEndpointTests()
    {
        Directory.CreateDirectory(RepositoryPath);
        _server = new ServerHarness(AppHarness.Create()
            .WithGit(new FakeGit().WithRepository(RepositoryPath))
            .WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "false"));
    }

    private string RepositoryPath => Path.Combine(_root, "repo");

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    [Fact]
    public async Task Register_create_lane_and_read_radar()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        using var registered = await _server.Ui.Http.PostAsJsonAsync(ApiRoutes.Repositories.Collection, new RegisterRepositoryRequest(RepositoryPath), ContractsJsonContext.Default.RegisterRepositoryRequest, cancellationToken);
        registered.StatusCode.Should().Be(HttpStatusCode.Created);
        var repository = (await registered.Content.ReadFromJsonAsync(ContractsJsonContext.Default.RepositoryContract, cancellationToken))!;

        using var again = await _server.Ui.Http.PostAsJsonAsync(ApiRoutes.Repositories.Collection, new RegisterRepositoryRequest(RepositoryPath), ContractsJsonContext.Default.RegisterRepositoryRequest, cancellationToken);
        again.StatusCode.Should().Be(HttpStatusCode.OK);

        var lanesRoute = Route(ApiRoutes.Repositories.Lanes, repository.Id);
        using var created = await _server.Ui.Http.PostAsJsonAsync(lanesRoute, new CreateLaneRequest("feature"), ContractsJsonContext.Default.CreateLaneRequest, cancellationToken);
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        var lanes = await _server.Ui.Http.GetFromJsonAsync(lanesRoute, ContractsJsonContext.Default.IReadOnlyListLaneContract, cancellationToken);
        lanes!.Select(lane => lane.Name).Should().Contain("feature");

        var radar = await _server.Ui.Http.GetFromJsonAsync(Route(ApiRoutes.Repositories.Radar, repository.Id), ContractsJsonContext.Default.RadarSnapshotContract, cancellationToken);
        radar!.RepositoryId.Should().Be(repository.Id);
    }

    [Fact]
    public async Task Unknown_repository_is_not_found()
    {
        using var response = await _server.Ui.GetAsync(Route(ApiRoutes.Repositories.Lanes, Guid.NewGuid()), TestContext.Current.CancellationToken);

        response.Should().HaveStatusCode(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Invalid_file_path_is_rejected()
    {
        var route = Route(ApiRoutes.Repositories.LaneFile, Guid.NewGuid()).Replace("{laneId}", Guid.NewGuid().ToString(), StringComparison.Ordinal);

        using var response = await _server.Ui.GetAsync(route + "?path=../secret", TestContext.Current.CancellationToken);

        response.Should().HaveStatusCode(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Editors_answer()
    {
        using var response = await _server.Ui.GetAsync(ApiRoutes.Settings.Editors, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static string Route(string template, Guid repositoryId) =>
        template.Replace("{repositoryId}", repositoryId.ToString(), StringComparison.Ordinal);
}
