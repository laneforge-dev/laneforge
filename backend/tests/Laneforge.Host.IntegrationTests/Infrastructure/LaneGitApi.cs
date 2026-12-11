using Laneforge.Contracts.Features.LaneGit.Endpoints.CommitLaneChanges;
using Laneforge.Contracts.Features.LaneGit.Endpoints.SyncLane;
using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Contracts.Features.Radar.Endpoints.CreateLane;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class LaneGitApi
{
    public static async Task<LaneContract> CreateLaneAsync(
        HttpClient client,
        Guid repositoryId,
        string name,
        CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Lanes, repositoryId),
            new CreateLaneRequest(name),
            LaneforgeJsonContext.Default.CreateLaneRequest,
            cancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneContract, cancellationToken))!;
    }

    public static async Task<LaneGitStatusContract> StatusAsync(
        HttpClient client,
        Guid repositoryId,
        string laneId,
        CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneGit, repositoryId, laneId),
            LaneforgeJsonContext.Default.LaneGitStatusContract,
            cancellationToken))!;

    public static Task<HttpResponseMessage> CommitAsync(
        HttpClient client,
        Guid repositoryId,
        string laneId,
        string message,
        IReadOnlyList<string> paths,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneGitCommit, repositoryId, laneId),
            new CommitLaneChangesRequest(message, paths),
            LaneforgeJsonContext.Default.CommitLaneChangesRequest,
            cancellationToken);

    public static Task<HttpResponseMessage> SyncAsync(
        HttpClient client,
        string route,
        Guid repositoryId,
        string laneId,
        bool keepConflicts,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            HostApi.Route(route, repositoryId, laneId),
            new SyncLaneRequest(keepConflicts),
            LaneforgeJsonContext.Default.SyncLaneRequest,
            cancellationToken);

    public static Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string route,
        Guid repositoryId,
        string laneId,
        CancellationToken cancellationToken) =>
        client.PostAsync(HostApi.Route(route, repositoryId, laneId), null, cancellationToken);

    public static async Task<LaneGitResultContract> ResultAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(cancellationToken));
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneGitResultContract, cancellationToken))!;
    }
}
