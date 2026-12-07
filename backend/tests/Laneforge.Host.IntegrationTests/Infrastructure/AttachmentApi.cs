using System.Net.Http.Headers;
using Laneforge.Contracts.Features.Agents.Endpoints.SendAgentMessage;
using Laneforge.Contracts.Features.Attachments.Endpoints.UploadAttachment;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class AttachmentApi
{
    public static Task<HttpResponseMessage> PostUploadAsync(
        HttpClient client,
        string name,
        string mediaType,
        byte[] content,
        CancellationToken cancellationToken)
    {
        var body = new ByteArrayContent(content);
        body.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        return client.PostAsync($"{ApiRoutes.Attachments.Collection}?name={Uri.EscapeDataString(name)}", body, cancellationToken);
    }

    public static async Task<UploadAttachmentResponse> UploadAsync(
        HttpClient client,
        string name,
        string mediaType,
        byte[] content,
        CancellationToken cancellationToken)
    {
        using var response = await PostUploadAsync(client, name, mediaType, content, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.UploadAttachmentResponse, cancellationToken))!;
    }

    public static Task<HttpResponseMessage> PostMessageAsync(
        HttpClient client,
        Guid agentId,
        string prompt,
        IReadOnlyList<Guid> attachmentIds,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            AgentApi.Route(ApiRoutes.Agents.Messages, agentId),
            new SendAgentMessageRequest(prompt, attachmentIds),
            LaneforgeJsonContext.Default.SendAgentMessageRequest,
            cancellationToken);

    public static string Route(Guid agentId, Guid attachmentId) =>
        AgentApi.Route(ApiRoutes.Agents.Attachment, agentId).Replace("{attachmentId}", attachmentId.ToString());
}
