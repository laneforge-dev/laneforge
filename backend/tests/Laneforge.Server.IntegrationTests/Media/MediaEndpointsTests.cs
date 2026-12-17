using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Blobs;
using Laneforge.App.Media.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Media.Models;
using Laneforge.Server.IntegrationTests.Support;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Server.IntegrationTests.Media;

public sealed class MediaEndpointsTests : IAsyncLifetime
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly ServerHarness _server = new(AppHarness.Create().WithFakeAgent(FakeAgent.Exclusive()));
    private AgentSessionRecord _session = null!;

    public async ValueTask InitializeAsync()
    {
        await _server.InitializeAsync();
        _session = await _server.AddSessionAsync();
    }

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_answers_the_page_shape()
    {
        var image = await AddImageAsync(2, AgentMediaSources.Tool);
        await AddFileAsync("notes.md", 1, AgentMediaSources.Mentioned);

        using var response = await _server.Ui.GetAsync(MediaPath() + "?limit=1", Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var page = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));
        page.RootElement.GetProperty("total").GetInt32().Should().Be(2);
        page.RootElement.GetProperty("nextCursor").GetString().Should().NotBeNullOrEmpty();
        var item = page.RootElement.GetProperty("items").EnumerateArray().Should().ContainSingle().Subject;
        item.GetProperty("id").GetGuid().Should().Be(image.Id);
        item.GetProperty("sessionId").GetGuid().Should().Be(_session.Id);
        item.GetProperty("kind").GetString().Should().Be("Image");
        item.GetProperty("sources").EnumerateArray().Select(source => source.GetString()).Should().Equal("Tool");
        item.GetProperty("missing").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task List_accepts_repeated_sources_and_kind()
    {
        var image = await AddImageAsync(3, AgentMediaSources.Tool);
        var written = await AddFileAsync("w.md", 2, AgentMediaSources.Written);
        await AddFileAsync("m.md", 1, AgentMediaSources.Mentioned);

        var bySources = await _server.Ui.Http.GetFromJsonAsync(MediaPath() + "?source=Tool&source=written", ContractsJsonContext.Default.GetAgentMediaResponse, Token);
        var byKind = await _server.Ui.Http.GetFromJsonAsync(MediaPath() + "?kind=File&source=Written", ContractsJsonContext.Default.GetAgentMediaResponse, Token);

        bySources!.Items.Select(item => item.Id).Should().Equal(image.Id, written.Id);
        byKind!.Items.Select(item => item.Id).Should().Equal(written.Id);
    }

    [Fact]
    public async Task Invalid_source_is_a_validation_problem()
    {
        using var response = await _server.Ui.GetAsync(MediaPath() + "?source=nope", Token);

        response.Should().BeProblem(HttpStatusCode.BadRequest, ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Image_content_streams_with_nosniff()
    {
        var image = await AddImageAsync(1, AgentMediaSources.Tool);

        using var response = await _server.Ui.GetAsync(ContentPath(image.Id), Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        response.Headers.GetValues("Content-Security-Policy").Single().Should().Contain("sandbox");
        (await response.Content.ReadAsByteArrayAsync(Token)).Should().Equal(Png);
    }

    [Fact]
    public async Task File_content_streams_from_disk()
    {
        var file = await AddFileAsync("notes.md", 1, AgentMediaSources.Written);

        using var response = await _server.Ui.GetAsync(ContentPath(file.Id), Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        (await response.Content.ReadAsStringAsync(Token)).Should().Be("# notes");
    }

    [Fact]
    public async Task Unknown_media_is_not_found()
    {
        using var content = await _server.Ui.GetAsync(ContentPath(Guid.NewGuid()), Token);
        using var open = await _server.Ui.Http.PostAsync(ContentPath(Guid.NewGuid()).Replace("/content", "/open", StringComparison.Ordinal), null, Token);

        content.Should().BeProblem(HttpStatusCode.NotFound, ErrorCodes.MediaNotFound);
        (await content.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain("\"values\":{\"mediaId\":");
        open.Should().BeProblem(HttpStatusCode.NotFound, ErrorCodes.MediaNotFound);
    }

    [Fact]
    public async Task Missing_file_is_not_found()
    {
        var file = await AddFileAsync("gone.md", 1, AgentMediaSources.Written);
        File.Delete(file.Path!);

        using var response = await _server.Ui.GetAsync(ContentPath(file.Id), Token);

        response.Should().BeProblem(HttpStatusCode.NotFound, ErrorCodes.MediaFileMissing);
    }

    private async Task<SessionMediaRecord> AddImageAsync(long sequence, AgentMediaSources sources)
    {
        var key = BlobKeys.Compute(Png);
        await _server.App.Services.GetRequiredService<IBlobStore>().PutAsync(key, new MemoryStream(Png), Token);
        var media = Row(AgentMediaKindContract.Image, "shot.png", "image/png", sequence, sources);
        media.BlobId = key;
        await _server.CommitAsync(work => work.Store.SessionMedia.Add(media));
        return media;
    }

    private async Task<SessionMediaRecord> AddFileAsync(string name, long sequence, AgentMediaSources sources)
    {
        var path = Path.Combine(_server.DataRoot, name);
        await File.WriteAllTextAsync(path, "# notes", Token);
        var media = Row(AgentMediaKindContract.File, name, "text/markdown", sequence, sources);
        media.Path = path;
        await _server.CommitAsync(work => work.Store.SessionMedia.Add(media));
        return media;
    }

    private SessionMediaRecord Row(AgentMediaKindContract kind, string name, string mediaType, long sequence, AgentMediaSources sources) => new()
    {
        Id = Guid.NewGuid(),
        SessionId = _session.Id,
        Kind = kind,
        Sources = (int)sources,
        Name = name,
        MediaType = mediaType,
        EventSequence = sequence,
        CreatedAt = _server.App.Time.GetUtcNow(),
        UpdatedAt = _server.App.Time.GetUtcNow()
    };

    private string MediaPath() => ApiRoutes.Agents.Media.Replace("{agentId}", _session.Id.ToString(), StringComparison.Ordinal);

    private string ContentPath(Guid mediaId) =>
        ApiRoutes.Agents.MediaContent
            .Replace("{agentId}", _session.Id.ToString(), StringComparison.Ordinal)
            .Replace("{mediaId}", mediaId.ToString(), StringComparison.Ordinal);
}
