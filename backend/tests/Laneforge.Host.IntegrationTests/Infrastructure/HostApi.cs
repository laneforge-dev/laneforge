using Laneforge.Contracts.Features.SessionImports.Endpoints.GetSessionImportDetails;
using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;
using Laneforge.Contracts.Features.SessionImports.Endpoints.ImportSessions;
using Laneforge.Contracts.Features.SessionImports.Endpoints.ScanSessions;
using Laneforge.Contracts.Features.SessionImports.Models;
using Laneforge.Contracts.Features.Settings.Endpoints.UpdateSettings;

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

    public static async Task SetDiscoveryAsync(HttpClient client, bool enabled, CancellationToken cancellationToken)
    {
        var current = (await client.GetFromJsonAsync(ApiRoutes.Settings.Root, LaneforgeJsonContext.Default.SettingsContract, cancellationToken))!;
        using var response = await client.PutAsJsonAsync(
            ApiRoutes.Settings.Root,
            new UpdateSettingsRequest(current.DefaultMode, current.ClaudePath, current.CodexPath, DiscoverSessions: enabled),
            LaneforgeJsonContext.Default.UpdateSettingsRequest,
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public static async Task<ScanSessionsResponse> ScanSessionsAsync(HttpClient client, CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync(ApiRoutes.SessionImports.Collection, LaneforgeJsonContext.Default.ScanSessionsResponse, cancellationToken))!;

    public static async Task<GetSessionImportDetailsResponse> GetSessionImportDetailsAsync(
        HttpClient client,
        AgentVendorContract vendor,
        string externalSessionId,
        CancellationToken cancellationToken) =>
        (await client.GetFromJsonAsync(
            $"{ApiRoutes.SessionImports.Collection}/{vendor}/{Uri.EscapeDataString(externalSessionId)}",
            LaneforgeJsonContext.Default.GetSessionImportDetailsResponse,
            cancellationToken))!;

    public static async Task<ImportSessionsResponse> ImportSessionsAsync(
        HttpClient client,
        IReadOnlyList<SessionImportKeyContract> sessions,
        CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            ApiRoutes.SessionImports.Collection,
            new ImportSessionsRequest(sessions),
            LaneforgeJsonContext.Default.ImportSessionsRequest,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.ImportSessionsResponse, cancellationToken))!;
    }
}
