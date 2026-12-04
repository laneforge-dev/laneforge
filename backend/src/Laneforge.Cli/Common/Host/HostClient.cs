using System.Net.Http.Headers;
using System.Text.Json.Serialization.Metadata;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Features.LiveSessions;
using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Cli.Common.Host;

[SingletonService]
internal sealed class HostClient
{
    private static readonly TimeSpan LauncherTimeout = TimeSpan.FromSeconds(6);

    public Task<IReadOnlyList<AgentSessionContract>> GetAgentsAsync(CancellationToken cancellationToken) =>
        GetAsync(ApiRoutes.Hooks.CliAgents, CliJsonContext.Default.IReadOnlyListAgentSessionContract, cancellationToken);

    public async Task<string?> PostLauncherAsync(ClaudeLauncherContract input, CancellationToken cancellationToken)
    {
        var response = await PostHookAsync(
            ApiRoutes.Hooks.ClaudeCodeLauncher,
            JsonSerializer.SerializeToUtf8Bytes(input, CliJsonContext.Default.ClaudeLauncherContract),
            LauncherTimeout,
            cancellationToken);
        return response.Status == HookResponseStatus.Delivered ? System.Text.Encoding.UTF8.GetString(response.Body) : null;
    }

    public async Task<HookResponse> PostHookAsync(string route, byte[] body, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var discovery = await ReadDiscoveryFileAsync(cancellationToken);
        if (discovery is null)
        {
            return HookResponse.Unreachable;
        }

        using var client = CreateClient(discovery);
        client.Timeout = timeout;
        using var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        try
        {
            using var response = await client.PostAsync(route, content, cancellationToken);
            return response.IsSuccessStatusCode
                ? new HookResponse(HookResponseStatus.Delivered, await response.Content.ReadAsByteArrayAsync(cancellationToken))
                : HookResponse.Rejected;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            return HookResponse.Unreachable;
        }
    }

    private static async Task<T> GetAsync<T>(string route, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
    {
        var discovery = await ReadDiscoveryFileAsync(cancellationToken) ?? throw new HostNotRunningException();
        using var client = CreateClient(discovery);
        HttpResponseMessage response;
        try
        {
            response = await client.GetAsync(route, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new HostNotRunningException();
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new HostRequestFailedException($"Laneforge returned {(int)response.StatusCode} {response.ReasonPhrase}.");
            }

            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                return await JsonSerializer.DeserializeAsync(stream, typeInfo, cancellationToken)
                       ?? throw new HostRequestFailedException("Laneforge returned an empty response.");
            }
            catch (JsonException)
            {
                throw new HostRequestFailedException("Laneforge returned an invalid response.");
            }
        }
    }

    private static HttpClient CreateClient(DiscoveryFileContract discovery)
    {
        var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{discovery.Port}") };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", discovery.Token);
        return client;
    }

    private static async Task<DiscoveryFileContract?> ReadDiscoveryFileAsync(CancellationToken cancellationToken)
    {
        try
        {
            return JsonSerializer.Deserialize(
                await File.ReadAllTextAsync(DiscoveryFile.ResolvePath(), cancellationToken),
                CliJsonContext.Default.DiscoveryFileContract);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
