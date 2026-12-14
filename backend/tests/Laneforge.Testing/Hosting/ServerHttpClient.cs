using System.Net.Http.Headers;

namespace Laneforge.Testing.Hosting;

public sealed class ServerHttpClient : IDisposable
{
    internal ServerHttpClient(Uri baseAddress, string? token)
    {
        Http = new HttpClient { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(30) };
        if (token is not null)
        {
            Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    public HttpClient Http { get; }

    public Task<HttpResponseMessage> GetAsync(string path, CancellationToken cancellationToken = default) =>
        Http.GetAsync(path, cancellationToken);

    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken = default) =>
        Http.SendAsync(request, cancellationToken);

    public void Dispose() => Http.Dispose();
}
