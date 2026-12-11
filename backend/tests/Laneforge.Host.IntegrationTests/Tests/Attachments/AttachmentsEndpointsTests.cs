using System.Text;
using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;
using Laneforge.Core.Abstraction.Blobs;
using Laneforge.Core.Attachments;
using Laneforge.Core.Blobs;

namespace Laneforge.Host.IntegrationTests.Tests.Attachments;

public sealed class AttachmentsEndpointsTests
{
    private string Cwd { get; set; } = "/tmp/attachment-session";

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private static readonly byte[] Docx = Encoding.UTF8.GetBytes("PK fake docx");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Upload_Should_StageFileOutsideRepository_And_Delete_Should_RemoveIt()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var store = server.GetRequiredService<AttachmentStore>();
        var blobs = server.GetRequiredService<IBlobStore>();

        var uploaded = await AttachmentApi.UploadAsync(server.Client, "screen shot.png", "image/png", Png, Token);
        var staged = await store.FindStagedAsync(uploaded.Id, Token);
        using var deleted = await server.Client.DeleteAsync(
            ApiRoutes.Attachments.ById.Replace("{attachmentId}", uploaded.Id.ToString()),
            Token);

        uploaded.Name.Should().Be("screen shot.png");
        uploaded.MediaType.Should().Be("image/png");
        uploaded.SizeBytes.Should().Be(Png.Length);
        uploaded.Kind.Should().Be(AgentAttachmentKindContract.Image);
        staged!.BlobKey.Should().Be(BlobKeys.Compute(Png));
        (await blobs.ExistsAsync(staged.BlobKey, Token)).Should().BeTrue();
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await store.FindStagedAsync(uploaded.Id, Token)).Should().BeNull();
    }

    [Fact]
    public async Task Upload_Should_Return400WithReason_When_FileIsEmpty()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await AttachmentApi.PostUploadAsync(server.Client, "empty.txt", "text/plain", [], Token);
        var problem = await ProblemResponse.ReadAsync(response, Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.ErrorCode.Should().Be(ErrorCodes.AttachmentRejected);
        problem.Detail.Should().Be("empty.txt is empty.");
    }

    [Fact]
    public async Task SendAgentMessage_Should_SendImageNativelyAndFileByPath_When_ClaudeSessionIsLive()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "attach", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var image = await AttachmentApi.UploadAsync(server.Client, "shot.png", "image/png", Png, Token);
        var document = await AttachmentApi.UploadAsync(server.Client, "notes.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", Docx, Token);

        using var response = await AttachmentApi.PostMessageAsync(server.Client, session.Id, "Look", [image.Id, document.Id], Token);
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 2, Token);
        var store = server.GetRequiredService<AttachmentStore>();
        var storedDocument = (await store.FindAsync(session.Id, document.Id, Token))!;
        using var served = await server.Client.GetAsync(AttachmentApi.Route(session.Id, image.Id), Token);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var prompt = events.Last(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt);
        prompt.Text.Should().Be("Look");
        prompt.Attachments.Select(attachment => (attachment.Id, attachment.Kind, attachment.Delivery)).Should().Equal(
            (image.Id, AgentAttachmentKindContract.Image, AgentAttachmentDeliveryContract.Native),
            (document.Id, AgentAttachmentKindContract.File, AgentAttachmentDeliveryContract.Path));
        var reply = events.Last(agentEvent => agentEvent.Kind == AgentEventKindContract.Text).Text;
        reply.Should().Contain("[images:1 documents:0]").And.Contain(storedDocument.FilePath).And.NotContain("shot.png");
        storedDocument.FilePath.Should().StartWith(store.SessionDirectory(session.Id));
        (await File.ReadAllBytesAsync(storedDocument.FilePath, Token)).Should().Equal(Docx);
        Directory.EnumerateFiles(session.Cwd, "*", SearchOption.AllDirectories)
            .Should().NotContain(path => path.EndsWith("shot.png", StringComparison.Ordinal) || path.EndsWith("notes.docx", StringComparison.Ordinal));
        served.StatusCode.Should().Be(HttpStatusCode.OK);
        served.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        (await served.Content.ReadAsByteArrayAsync(Token)).Should().Equal(Png);
    }

    [Fact]
    public async Task StartAgent_Should_SendLocalImageToCodex_When_OnlyAnAttachmentIsGiven()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var image = await AttachmentApi.UploadAsync(server.Client, "bug.png", "image/png", Png, Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.Codex, registered.Id, "codex-image", "", AttachmentIds: [image.Id]),
            Token);
        var session = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        var events = await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        session.Title.Should().Be("bug.png");
        events.First(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt).Attachments
            .Should().ContainSingle(attachment => attachment.Delivery == AgentAttachmentDeliveryContract.Native);
        events.Should().Contain(agentEvent => agentEvent.Kind == AgentEventKindContract.Text && agentEvent.Text!.Contains("[localImages:1]"));
    }

    [Fact]
    public async Task SendAgentMessage_Should_Return400_When_AttachmentIsUnknownOrMessageIsEmpty()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "reject", "hello", Token);

        using var unknown = await AttachmentApi.PostMessageAsync(server.Client, session.Id, "Look", [Guid.NewGuid()], Token);
        using var empty = await AttachmentApi.PostMessageAsync(server.Client, session.Id, "", [], Token);

        unknown.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(unknown, Token)).ErrorCode.Should().Be(ErrorCodes.AttachmentRejected);
        empty.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(empty, Token)).ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task RemoveRepository_Should_DeleteSessionAttachments()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var image = await AttachmentApi.UploadAsync(server.Client, "shot.png", "image/png", Png, Token);
        using var started = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, registered.Id, "cleanup", "hi", AttachmentIds: [image.Id]),
            Token);
        var session = (await started.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var store = server.GetRequiredService<AttachmentStore>();
        Directory.Exists(store.SessionDirectory(session.Id)).Should().BeTrue();

        using var removed = await server.Client.DeleteAsync(HostApi.Route(ApiRoutes.Repositories.ById, registered.Id), Token);

        removed.IsSuccessStatusCode.Should().BeTrue();
        Directory.Exists(store.SessionDirectory(session.Id)).Should().BeFalse();
        (await store.FindAsync(session.Id, image.Id, Token)).Should().BeNull();
    }

    [Fact]
    public async Task QueuedLiveMessage_Should_CarryAttachmentsByPath_And_ShowThemAfterDelivery()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        Cwd = await server.ObservedWorkspaceAsync(Token);
        var externalId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, Cwd, externalId),
            ObservedLogs.ClaudeUser(externalId, Cwd, "Look around"),
            Token);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == externalId, Token);
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
        var image = await AttachmentApi.UploadAsync(server.Client, "shot.png", "image/png", Png, Token);
        var other = await AttachmentApi.UploadAsync(server.Client, "drop.txt", "text/plain", "x"u8.ToArray(), Token);
        var store = server.GetRequiredService<AttachmentStore>();

        using var queuedResponse = await AttachmentApi.PostMessageAsync(server.Client, session.Id, "See this", [image.Id], Token);
        var queued = (await queuedResponse.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        using var cancelledResponse = await AttachmentApi.PostMessageAsync(server.Client, session.Id, "Never mind", [other.Id], Token);
        var cancelledMessage = (await cancelledResponse.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!
            .QueuedMessages[1];
        (await server.Client.DeleteAsync(
            AgentApi.Route(ApiRoutes.Agents.QueuedMessage, session.Id).Replace("{messageId}", cancelledMessage.Id.ToString()),
            Token)).Dispose();
        using var stop = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);
        var output = (await stop.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.ClaudeStopHookOutputContract, Token))!;
        await File.AppendAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, Cwd, externalId),
            ObservedLogs.ClaudeStopHookFeedback(externalId, Cwd, output.Reason),
            Token);
        var events = await AgentApi.WaitForEventsAsync(
            server.Client,
            session.Id,
            list => list.Count(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt) == 2,
            Token);

        queued.QueuedMessages.Single().Attachments.Should().ContainSingle(attachment =>
            attachment.Id == image.Id && attachment.Delivery == AgentAttachmentDeliveryContract.Path);
        (await store.FindAsync(session.Id, other.Id, Token)).Should().BeNull();
        var queuedImage = (await store.FindAsync(session.Id, image.Id, Token))!;
        output.Reason.Should().Contain(queuedImage.FilePath);
        File.Exists(queuedImage.FilePath).Should().BeTrue();
        var delivered = events.Last(agentEvent => agentEvent.Kind == AgentEventKindContract.Prompt);
        delivered.Text.Should().Be("See this");
        delivered.Attachments.Should().ContainSingle(attachment => attachment.Id == image.Id && attachment.Name == "shot.png");
    }
}
