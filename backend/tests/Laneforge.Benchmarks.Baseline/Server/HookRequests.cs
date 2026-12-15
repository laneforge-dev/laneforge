using System.Net.Http.Headers;

namespace Laneforge.Benchmarks.Baseline.Server;

internal static class HookRequests
{
    private static readonly MediaTypeHeaderValue Json = new("application/json");

    public static async Task<int> PostAsync(HttpClient client, string route, byte[] body)
    {
        using var content = new ByteArrayContent(body);
        content.Headers.ContentType = Json;
        using var response = await client.PostAsync(route, content);
        var reply = await response.Content.ReadAsByteArrayAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{route} answered {(int)response.StatusCode}");
        }

        return (int)response.StatusCode + reply.Length;
    }
}
