using System.Text;
using System.Text.Json;
using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class HookApi
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(15);

    public static async Task<HttpClient> CreateClientAsync(HostTestServer server, CancellationToken cancellationToken)
    {
        var discovery = await ReadDiscoveryAsync(server, cancellationToken);
        return server.CreateClient(discovery.Token);
    }

    public static async Task<HookDiscoveryContract> ReadDiscoveryAsync(HostTestServer server, CancellationToken cancellationToken) =>
        (await Eventually.WaitForAsync(
            async () => File.Exists(server.HookDiscoveryFilePath)
                ? JsonSerializer.Deserialize(
                    await File.ReadAllTextAsync(server.HookDiscoveryFilePath, cancellationToken),
                    LaneforgeJsonContext.Default.HookDiscoveryContract)
                : null,
            discovery => discovery is not null,
            _ => "The hook discovery file did not appear in time.",
            WaitTimeout,
            TimeSpan.FromMilliseconds(50),
            cancellationToken))!;

    public static Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string route,
        string sessionId,
        CancellationToken cancellationToken) =>
        client.PostAsync(
            route,
            new StringContent(
                $$"""{"session_id":"{{sessionId}}","cwd":"/tmp","hook_event_name":"Stop","stop_hook_active":false}""",
                Encoding.UTF8,
                "application/json"),
            cancellationToken);
}
