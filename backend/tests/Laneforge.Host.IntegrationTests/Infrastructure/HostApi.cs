using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class HostApi
{
    public static string Route(string template, Guid repositoryId, string? laneId = null)
    {
        var route = template.Replace("{repositoryId}", repositoryId.ToString());
        return laneId is null ? route : route.Replace("{laneId}", Uri.EscapeDataString(laneId));
    }

    public static async Task<RegisterRepositoryResponse> RegisterAsync(
        HttpClient client,
        string path,
        CancellationToken cancellationToken,
        string? baseBranch = null)
    {
        using var response = await client.PostAsJsonAsync(
            ApiRoutes.Repositories.Collection,
            new RegisterRepositoryRequest(path, baseBranch),
            LaneforgeJsonContext.Default.RegisterRepositoryRequest,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync(
            LaneforgeJsonContext.Default.RegisterRepositoryResponse,
            cancellationToken))!;
    }
}
