using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.Media.Endpoints.GetAgentMedia;
using Laneforge.Contracts.Features.Media.Models;
using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Abstraction.Media;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.Media.Models;
using Laneforge.Core.Store.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Host.IntegrationTests.Tests.Media;

public sealed class MediaEndpointsTests : IDisposable
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(15);

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly RecordingFileLauncher _launcher = new();

    public MediaEndpointsTests()
    {
        Directory.CreateDirectory(_root);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAgentMedia_Should_PageNewestFirst_When_LimitIsSmallerThanTotal()
    {
        await using var server = await StartAsync();
        var sessionId = await AddSessionAsync(server);
        for (var sequence = 1; sequence <= 3; sequence++)
        {
            await RegisterAsync(server, sessionId, sequence, FileCapture(WriteFile($"f{sequence}.txt"), MediaSources.Written));
        }

        var first = await GetMediaAsync(server, sessionId, "?limit=2");
        var second = await GetMediaAsync(server, sessionId, $"?limit=2&before={first.NextCursor}");

        first.Items.Select(item => item.Name).Should().Equal("f3.txt", "f2.txt");
        first.Total.Should().Be(3);
        second.Items.Select(item => item.Name).Should().Equal("f1.txt");
        second.NextCursor.Should().BeNull();
    }

    [Fact]
    public async Task GetAgentMedia_Should_FilterBySourcesKindAndSearch_When_QueryIsGiven()
    {
        await using var server = await StartAsync();
        var sessionId = await AddSessionAsync(server);
        await RegisterAsync(server, sessionId, 1, ImageCapture(MediaSources.Tool));
        await RegisterAsync(server, sessionId, 2, FileCapture(WriteFile("Plan.md"), MediaSources.Written));
        await RegisterAsync(server, sessionId, 3, FileCapture(WriteFile("notes.txt"), MediaSources.Mentioned));
        await RegisterAsync(server, sessionId, 4, FileCapture(WriteFile("deliverable.zip"), MediaSources.Sent));

        var outputs = await GetMediaAsync(server, sessionId, "?source=Sent&source=Written");
        var images = await GetMediaAsync(server, sessionId, "?kind=Image");
        var search = await GetMediaAsync(server, sessionId, "?q=PLAN");

        outputs.Items.Select(item => item.Name).Should().Equal("deliverable.zip", "Plan.md");
        outputs.Total.Should().Be(2);
        images.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Kind = AgentMediaKindContract.Image,
            Sources = new[] { AgentMediaSourceContract.Tool },
            MediaType = "image/png",
            Missing = false
        });
        search.Items.Select(item => item.Name).Should().Equal("Plan.md");
    }

    [Fact]
    public async Task GetAgentMedia_Should_ReturnPageAroundItem_And_MarkMissingFiles()
    {
        await using var server = await StartAsync();
        var sessionId = await AddSessionAsync(server);
        List<Guid> ids = [];
        for (var sequence = 1; sequence <= 5; sequence++)
        {
            ids.Add((await RegisterAsync(server, sessionId, sequence, FileCapture(WriteFile($"g{sequence}.txt"), MediaSources.Written))).Single().Id);
        }

        File.Delete(Path.Combine(_root, "g2.txt"));
        var around = await GetMediaAsync(server, sessionId, $"?around={ids[1]}&limit=2");

        around.Items.Select(item => item.Name).Should().Equal("g5.txt", "g4.txt", "g3.txt", "g2.txt");
        around.Items.Select(item => item.Missing).Should().Equal(false, false, false, true);
        around.NextCursor.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAgentMedia_Should_Return400_When_QueryValuesAreInvalid()
    {
        await using var server = await StartAsync();
        var sessionId = await AddSessionAsync(server);

        using var badKind = await server.Client.GetAsync(MediaRoute(sessionId) + "?kind=Video", Token);
        using var badSource = await server.Client.GetAsync(MediaRoute(sessionId) + "?source=Tool&source=7", Token);
        using var badCursor = await server.Client.GetAsync(MediaRoute(sessionId) + "?before=oops", Token);
        using var badLimit = await server.Client.GetAsync(MediaRoute(sessionId) + "?limit=0", Token);

        new[] { badKind, badSource, badCursor, badLimit }.Select(response => response.StatusCode)
            .Should().AllBeEquivalentTo(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAgentMedia_Should_Return404_When_AgentIsUnknown()
    {
        await using var server = await StartAsync();

        using var response = await server.Client.GetAsync(MediaRoute(Guid.NewGuid()), Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAgentMediaContent_Should_StreamImage_And_Return404ForFiles()
    {
        await using var server = await StartAsync();
        var sessionId = await AddSessionAsync(server);
        var image = (await RegisterAsync(server, sessionId, 1, ImageCapture(MediaSources.Generated))).Single();
        var file = (await RegisterAsync(server, sessionId, 2, FileCapture(WriteFile("a.txt"), MediaSources.Written))).Single();

        using var imageResponse = await server.Client.GetAsync(ItemRoute(ApiRoutes.Agents.MediaContent, sessionId, image.Id), Token);
        using var fileResponse = await server.Client.GetAsync(ItemRoute(ApiRoutes.Agents.MediaContent, sessionId, file.Id), Token);
        using var otherSession = await server.Client.GetAsync(ItemRoute(ApiRoutes.Agents.MediaContent, Guid.NewGuid(), image.Id), Token);

        imageResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        imageResponse.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        imageResponse.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        (await imageResponse.Content.ReadAsByteArrayAsync(Token)).Should().Equal(Png);
        fileResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(fileResponse, Token)).ErrorCode.Should().Be(ErrorCodes.MediaNotFound);
        otherSession.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OpenAndReveal_Should_LaunchFile_When_FileExists()
    {
        await using var server = await StartAsync();
        var sessionId = await AddSessionAsync(server);
        var path = WriteFile("report.pdf");
        var file = (await RegisterAsync(server, sessionId, 1, FileCapture(path, MediaSources.Sent))).Single();

        using var opened = await server.Client.PostAsync(ItemRoute(ApiRoutes.Agents.MediaOpen, sessionId, file.Id), null, Token);
        using var revealed = await server.Client.PostAsync(ItemRoute(ApiRoutes.Agents.MediaReveal, sessionId, file.Id), null, Token);

        opened.StatusCode.Should().Be(HttpStatusCode.NoContent);
        revealed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        _launcher.Launches.Should().Equal($"open {path}", $"reveal {path}");
    }

    [Fact]
    public async Task OpenAndReveal_Should_ReturnProblem_When_MediaIsUnknownOrFileIsGone()
    {
        await using var server = await StartAsync();
        var sessionId = await AddSessionAsync(server);
        var path = WriteFile("gone.txt");
        var file = (await RegisterAsync(server, sessionId, 1, FileCapture(path, MediaSources.Written))).Single();
        File.Delete(path);

        using var unknown = await server.Client.PostAsync(ItemRoute(ApiRoutes.Agents.MediaOpen, sessionId, Guid.NewGuid()), null, Token);
        using var gone = await server.Client.PostAsync(ItemRoute(ApiRoutes.Agents.MediaReveal, sessionId, file.Id), null, Token);

        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(unknown, Token)).ErrorCode.Should().Be(ErrorCodes.MediaNotFound);
        gone.StatusCode.Should().Be(HttpStatusCode.Gone);
        (await ProblemResponse.ReadAsync(gone, Token)).ErrorCode.Should().Be(ErrorCodes.MediaFileMissing);
        _launcher.Launches.Should().BeEmpty();
    }

    [Fact]
    public async Task ObservedEvent_Should_RegisterCapturesAndStoreReferences_When_ParserReturnsMedia()
    {
        var logs = Path.Combine(_root, "logs");
        Directory.CreateDirectory(logs);
        await using var server = await StartAsync(services => services.AddSingleton<IObservedSessionSource>(new MediaObservedSource(logs)));
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);
        var workspace = await server.ObservedWorkspaceAsync(Token);
        var externalId = Guid.NewGuid().ToString();
        var written = WriteFile("output.csv");

        await File.WriteAllTextAsync(Path.Combine(logs, "session.media"), $"{externalId}\n{workspace}\n{written}\n", Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == externalId, Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Count == 2, Token);
        var media = await GetMediaAsync(server, session.Id, "");
        var pushed = await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.AgentMediaUpdated, WaitTimeout, Token);

        var references = events[1].Media!;
        references.Select(reference => (reference.Kind, reference.Name, reference.Line))
            .Should().Equal((AgentMediaKindContract.Image, "shot.png", null), (AgentMediaKindContract.File, "output.csv", 3));
        media.Items.Select(item => item.Id).Should().BeEquivalentTo(references.Select(reference => reference.Id));
        media.Items.Should().AllSatisfy(item => item.EventSequence.Should().Be(events[1].Sequence));
        JsonSerializer.Deserialize(pushed.Data, LaneforgeJsonContext.Default.AgentMediaContract)!.SessionId.Should().Be(session.Id);
        events[0].Media.Should().BeEmpty();
    }

    public void Dispose() => TestDirectory.Delete(_root);

    private static MediaCapture ImageCapture(MediaSources source) => new(MediaKind.Image, source, "shot.png", "image/png", Png);

    private static MediaCapture FileCapture(string path, MediaSources source) =>
        new(MediaKind.File, source, Path.GetFileName(path), Path: path);

    private static string MediaRoute(Guid agentId) => ApiRoutes.Agents.Media.Replace("{agentId}", agentId.ToString());

    private static string ItemRoute(string template, Guid agentId, Guid mediaId) =>
        template.Replace("{agentId}", agentId.ToString()).Replace("{mediaId}", mediaId.ToString());

    private static async Task<GetAgentMediaResponse> GetMediaAsync(HostTestServer server, Guid agentId, string query) =>
        (await server.Client.GetFromJsonAsync(MediaRoute(agentId) + query, LaneforgeJsonContext.Default.GetAgentMediaResponse, Token))!;

    private static Task<IReadOnlyList<MediaReference>> RegisterAsync(
        HostTestServer server,
        Guid sessionId,
        long eventSequence,
        MediaCapture capture) =>
        server.InScopeAsync(services =>
            services.GetRequiredService<ISessionMediaRegistry>().RegisterAsync(sessionId, eventSequence, [capture], Token));

    private static async Task<Guid> AddSessionAsync(HostTestServer server)
    {
        var session = new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Observed,
            AgentVendor.ClaudeCode,
            null,
            null,
            Guid.NewGuid().ToString(),
            "/tmp/media-session",
            null,
            AgentSessionStatus.Stopped,
            "Media",
            null,
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(-1));
        await server.InScopeAsync(async services =>
        {
            var database = services.GetRequiredService<ILaneforgeDatabase>();
            database.AgentSessions.Add(session);
            await database.SaveChangesAsync(Token);
        });
        return session.Id;
    }

    private Task<HostTestServer> StartAsync(Action<IServiceCollection>? configure = null) =>
        HostTestServer.StartAsync(
            cancellationToken: Token,
            configureServices: services =>
            {
                services.RemoveAll<IFileLauncher>();
                services.AddSingleton<IFileLauncher>(_launcher);
                configure?.Invoke(services);
            });

    private string WriteFile(string name)
    {
        var path = Path.Combine(_root, name);
        File.WriteAllText(path, "content");
        return path;
    }
}
