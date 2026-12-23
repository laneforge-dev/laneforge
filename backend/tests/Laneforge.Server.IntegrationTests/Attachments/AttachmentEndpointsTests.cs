using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Attachments.Upload;
using Laneforge.Contracts.Attachments.Responses;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Server.IntegrationTests.Support;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Server.IntegrationTests.Attachments;

public sealed class AttachmentEndpointsTests : IAsyncLifetime
{
    private readonly ServerHarness _server = new(AppHarness.Create().WithFakeAgent(FakeAgent.Exclusive()));

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Upload_answers_created_with_its_location()
    {
        using var response = await UploadAsync("shot.png", "image/png", [1, 2, 3]);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var uploaded = await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.UploadAttachmentResponse, Token);
        uploaded.Should().BeEquivalentTo(new { Name = "shot.png", MediaType = "image/png", SizeBytes = 3L, Kind = AgentAttachmentKindContract.Image });
        response.Headers.Location!.OriginalString.Should().Be(ApiRoutes.Attachments.ById.Replace("{attachmentId}", uploaded!.Id.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task Empty_upload_is_rejected()
    {
        using var response = await UploadAsync("empty.txt", "text/plain", []);

        response.Should().BeProblem(HttpStatusCode.BadRequest, ErrorCodes.AttachmentRejected);
    }

    [Fact]
    public async Task Upload_over_the_limit_is_rejected_from_the_content_length_without_reading_the_body()
    {
        using var handler = new SocketsHttpHandler { Expect100ContinueTimeout = TimeSpan.FromSeconds(30) };
        using var http = new HttpClient(handler) { BaseAddress = _server.BaseAddress };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _server.UiToken);
        var content = new UnsentContent(UploadAttachmentCommand.MaxFileBytes + 1);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiRoutes.Attachments.Collection + "?name=big.zip") { Content = content };
        request.Headers.ExpectContinue = true;

        using var response = await http.SendAsync(request, Token);

        response.Should().BeProblem(HttpStatusCode.BadRequest, ErrorCodes.AttachmentRejected);
        content.Started.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_answers_no_content_and_is_idempotent()
    {
        using var upload = await UploadAsync("a.txt", "text/plain", [1]);
        var uploaded = await upload.Content.ReadFromJsonAsync(ContractsJsonContext.Default.UploadAttachmentResponse, Token);
        var path = ApiRoutes.Attachments.ById.Replace("{attachmentId}", uploaded!.Id.ToString(), StringComparison.Ordinal);

        using var first = await _server.Ui.Http.DeleteAsync(path, Token);
        using var second = await _server.Ui.Http.DeleteAsync(path, Token);

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Committed_image_streams_with_nosniff_and_ranges()
    {
        var session = await _server.AddSessionAsync();
        var attachmentId = await CommitAsync(session.Id, "shot.png", "image/png", [10, 20, 30, 40, 50]);
        var path = AttachmentPath(session.Id, attachmentId);

        using var full = await _server.Ui.GetAsync(path, Token);
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Range = new RangeHeaderValue(1, 2);
        using var partial = await _server.Ui.SendAsync(request, Token);

        full.StatusCode.Should().Be(HttpStatusCode.OK);
        full.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        full.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        full.Headers.AcceptRanges.Should().Contain("bytes");
        (await full.Content.ReadAsByteArrayAsync(Token)).Should().Equal(10, 20, 30, 40, 50);
        partial.StatusCode.Should().Be(HttpStatusCode.PartialContent);
        (await partial.Content.ReadAsByteArrayAsync(Token)).Should().Equal(20, 30);
    }

    [Fact]
    public async Task Committed_file_downloads_as_octet_stream_with_its_name()
    {
        var session = await _server.AddSessionAsync();
        var attachmentId = await CommitAsync(session.Id, "page.html", "text/html", "<p>"u8.ToArray());

        using var response = await _server.Ui.GetAsync(AttachmentPath(session.Id, attachmentId), Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/octet-stream");
        response.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("page.html");
        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
    }

    [Fact]
    public async Task Unknown_or_staged_attachment_is_not_found()
    {
        var session = await _server.AddSessionAsync();
        using var upload = await UploadAsync("a.txt", "text/plain", [1]);
        var staged = await upload.Content.ReadFromJsonAsync(ContractsJsonContext.Default.UploadAttachmentResponse, Token);

        using var unknown = await _server.Ui.GetAsync(AttachmentPath(session.Id, Guid.NewGuid()), Token);
        using var notCommitted = await _server.Ui.GetAsync(AttachmentPath(session.Id, staged!.Id), Token);

        unknown.Should().BeProblem(HttpStatusCode.NotFound, ErrorCodes.AttachmentNotFound);
        notCommitted.Should().BeProblem(HttpStatusCode.NotFound, ErrorCodes.AttachmentNotFound);
    }

    private async Task<HttpResponseMessage> UploadAsync(string name, string mediaType, byte[] bytes)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        return await _server.Ui.Http.PostAsync(ApiRoutes.Attachments.Collection + "?name=" + Uri.EscapeDataString(name), content, Token);
    }

    private async Task<Guid> CommitAsync(Guid sessionId, string name, string mediaType, byte[] bytes)
    {
        using var upload = await UploadAsync(name, mediaType, bytes);
        var uploaded = await upload.Content.ReadFromJsonAsync(ContractsJsonContext.Default.UploadAttachmentResponse, Token);
        await using var scope = _server.App.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        await scope.ServiceProvider.GetRequiredService<AttachmentStore>().CommitAsync(work, sessionId, [uploaded!.Id], Token);
        await work.CommitAsync(Token);
        return uploaded.Id;
    }

    private static string AttachmentPath(Guid sessionId, Guid attachmentId) =>
        ApiRoutes.Agents.Attachment
            .Replace("{agentId}", sessionId.ToString(), StringComparison.Ordinal)
            .Replace("{attachmentId}", attachmentId.ToString(), StringComparison.Ordinal);
}
