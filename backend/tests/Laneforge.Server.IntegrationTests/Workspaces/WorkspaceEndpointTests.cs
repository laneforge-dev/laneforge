using System.Net;
using System.Net.Http.Json;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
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
    public async Task Register_streams_the_added_repository()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var reader = _server.OpenEvents();
        await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);

        using var registered = await _server.Ui.Http.PostAsJsonAsync(ApiRoutes.Repositories.Collection, new RegisterRepositoryRequest(RepositoryPath), ContractsJsonContext.Default.RegisterRepositoryRequest, cancellationToken);
        var repository = (await registered.Content.ReadFromJsonAsync(ContractsJsonContext.Default.RepositoryContract, cancellationToken))!;

        var message = await reader.Should().ReceiveEventAsync(ClientEventTypes.RepositoryAdded, TestTimeouts.Default);
        message.Data.Should().Contain($"\"id\":\"{repository.Id}\"").And.Contain("\"mainLaneId\"");
    }

    [Fact]
    public async Task Create_a_lane_with_a_name_and_branch_then_rename_it()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var registered = await _server.Ui.Http.PostAsJsonAsync(ApiRoutes.Repositories.Collection, new RegisterRepositoryRequest(RepositoryPath), ContractsJsonContext.Default.RegisterRepositoryRequest, cancellationToken);
        var repository = (await registered.Content.ReadFromJsonAsync(ContractsJsonContext.Default.RepositoryContract, cancellationToken))!;

        using var created = await _server.Ui.Http.PostAsJsonAsync(
            Route(ApiRoutes.Repositories.Lanes, repository.Id),
            new CreateLaneRequest("Login fix", null, "feature/login"),
            ContractsJsonContext.Default.CreateLaneRequest,
            cancellationToken);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var lane = (await created.Content.ReadFromJsonAsync(ContractsJsonContext.Default.LaneContract, cancellationToken))!;
        lane.Name.Should().Be("Login fix");
        lane.Branch.Should().Be("feature/login");

        var laneRoute = Route(ApiRoutes.Repositories.LaneById, repository.Id).Replace("{laneId}", lane.Id.ToString(), StringComparison.Ordinal);
        using var renamed = await _server.Ui.Http.PatchAsJsonAsync(laneRoute, new RenameLaneRequest("Login redirect fix"), ContractsJsonContext.Default.RenameLaneRequest, cancellationToken);
        renamed.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = (await renamed.Content.ReadFromJsonAsync(ContractsJsonContext.Default.LaneContract, cancellationToken))!;
        result.Name.Should().Be("Login redirect fix");
        result.Branch.Should().Be("feature/login");

        using var taken = await _server.Ui.Http.PostAsJsonAsync(
            Route(ApiRoutes.Repositories.Lanes, repository.Id),
            new CreateLaneRequest("Other", null, "feature/login"),
            ContractsJsonContext.Default.CreateLaneRequest,
            cancellationToken);
        taken.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await taken.Content.ReadAsStringAsync(cancellationToken)).Should().Contain("Validation.BranchTaken");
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
