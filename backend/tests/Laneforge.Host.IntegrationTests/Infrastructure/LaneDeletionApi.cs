using Laneforge.Contracts.Features.LaneDeletions.Endpoints.DeleteLane;
using Laneforge.Contracts.Features.LaneDeletions.Models;
using Laneforge.Contracts.Features.Radar.Endpoints.CreateLane;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class LaneDeletionApi
{
    public static async Task<LaneDeletionPreviewContract> PreviewAsync(
        HttpClient client,
        Guid repositoryId,
        string laneId,
        CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneDeletion, repositoryId, laneId),
            LaneforgeJsonContext.Default.LaneDeletionPreviewContract,
            cancellationToken))!;

    public static Task<HttpResponseMessage> PostDeleteAsync(
        HttpClient client,
        Guid repositoryId,
        string laneId,
        DeleteLaneRequest request,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneDeletion, repositoryId, laneId),
            request,
            LaneforgeJsonContext.Default.DeleteLaneRequest,
            cancellationToken);

    public static async Task<LaneDeletionResultContract> DeleteAsync(
        HttpClient client,
        Guid repositoryId,
        string laneId,
        DeleteLaneRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await PostDeleteAsync(client, repositoryId, laneId, request, cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(cancellationToken));
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneDeletionResultContract, cancellationToken))!;
    }

    public static Task<HttpResponseMessage> CancelAsync(HttpClient client, Guid repositoryId, string laneId, CancellationToken cancellationToken) =>
        client.DeleteAsync(HostApi.Route(ApiRoutes.Repositories.LaneDeletion, repositoryId, laneId), cancellationToken);

    public static async Task<LaneContract> CreateLaneAsync(HttpClient client, Guid repositoryId, string name, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Lanes, repositoryId),
            new CreateLaneRequest(name),
            LaneforgeJsonContext.Default.CreateLaneRequest,
            cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneContract, cancellationToken))!;
    }

    public static async Task WaitUntilGoneAsync(HttpClient client, Guid sessionId, CancellationToken cancellationToken) =>
        await Eventually.WaitForAsync(
            () => AgentApi.ListSessionsAsync(client, cancellationToken),
            sessions => sessions.All(session => session.Id != sessionId),
            _ => $"Session {sessionId} was not deleted.",
            TimeSpan.FromSeconds(20),
            TimeSpan.FromMilliseconds(100),
            cancellationToken);
}
