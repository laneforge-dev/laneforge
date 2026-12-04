using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;

namespace Laneforge.Host.IntegrationTests.Tests.Events;

public sealed class EventsEndpointTests
{
    private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(15);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetEvents_Should_StreamReadyEvent_When_Connected()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await OpenStreamAsync(server);
        using var reader = new ServerSentEventReader(await response.Content.ReadAsStreamAsync(Token));
        var ready = await reader.ReadUntilAsync(_ => true, EventTimeout, Token);

        response.Content.Headers.ContentType!.MediaType.Should().Be("text/event-stream");
        ready.Type.Should().Be(ServerEventTypes.Ready);
        JsonSerializer.Deserialize(ready.Data, LaneforgeJsonContext.Default.ReadyEventContract).Should().NotBeNull();
    }

    [Fact]
    public async Task GetEvents_Should_Return401_When_TokenIsMissing()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var client = server.CreateClient(null);

        using var response = await client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetEvents_Should_PushRadarUpdate_When_FileInWorktreeIsEdited()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        await AssertRadarPushAfterEditAsync(server, repository, lanePath, registered.Id);
    }

    [Fact]
    public async Task GetEvents_Should_PushRadarUpdate_When_PollDetectsChangeWithoutWatcher()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?>
            {
                ["RadarOptions:WatchFileSystem"] = "false",
                ["RadarOptions:PollInterval"] = "00:00:00.200"
            },
            Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        await AssertRadarPushAfterEditAsync(server, repository, lanePath, registered.Id);
    }

    private static async Task AssertRadarPushAfterEditAsync(
        HostTestServer server,
        GitTestRepository repository,
        string lanePath,
        Guid repositoryId)
    {
        using var response = await OpenStreamAsync(server);
        using var reader = new ServerSentEventReader(await response.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, EventTimeout, Token);

        repository.WriteFile("src/App.cs", "class App { int Edited; }\n", lanePath);

        var update = await reader.ReadUntilAsync(
            serverEvent => serverEvent.Type == ServerEventTypes.RadarUpdated
                           && JsonSerializer.Deserialize(serverEvent.Data, LaneforgeJsonContext.Default.RadarSnapshotContract)!
                               .Lanes.Any(lane => lane.ChangedFiles.Any(file => file.Path == "src/App.cs")),
            EventTimeout,
            Token);

        var snapshot = JsonSerializer.Deserialize(update.Data, LaneforgeJsonContext.Default.RadarSnapshotContract)!;
        snapshot.RepositoryId.Should().Be(repositoryId);
        snapshot.Lanes.Single(lane => lane.Name == "lf/lane").HasUncommittedChanges.Should().BeTrue();
    }

    private static Task<HttpResponseMessage> OpenStreamAsync(HostTestServer server) =>
        server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
}
