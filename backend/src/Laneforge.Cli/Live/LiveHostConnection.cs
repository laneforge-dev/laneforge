using System.Net;
using System.Net.Http.Headers;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Discovery;
using Laneforge.Contracts.Json;

namespace Laneforge.Cli.Live;

[SingletonService]
internal sealed class LiveHostConnection(ILaneforgeDirectories directories, IBufferPool pool) : IDisposable
{
    private const int ReadSize = 4096;

    private readonly HttpClient _http = new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
    {
        Timeout = Timeout.InfiniteTimeSpan
    };

    private DiscoveryFileContents? _discovery;

    public Task<LiveResponse> PostAsync(string path, ReadOnlyMemory<byte> body, TimeSpan timeout, CancellationToken cancellationToken) =>
        ExchangeAsync(HttpMethod.Post, path, body, timeout, true, cancellationToken);

    public Task<LiveResponse> SendAnyStatusAsync(HttpMethod method, string path, ReadOnlyMemory<byte> body, TimeSpan timeout, CancellationToken cancellationToken) =>
        ExchangeAsync(method, path, body, timeout, false, cancellationToken);

    private async Task<LiveResponse> ExchangeAsync(
        HttpMethod method,
        string path,
        ReadOnlyMemory<byte> body,
        TimeSpan timeout,
        bool failOnError,
        CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            using var response = await SendAsync(method, path, body, limit.Token);
            return await ReadAsync(response, failOnError, limit.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw LiveRequestFailedException.TimedOut();
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            _discovery = null;
            throw new LiveHostNotRunningException();
        }
    }

    public void Dispose() => _http.Dispose();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        if (_discovery is { } known)
        {
            try
            {
                var response = await SendAsync(known, method, path, body, cancellationToken);
                if (response.StatusCode != HttpStatusCode.Unauthorized)
                {
                    return response;
                }

                response.Dispose();
            }
            catch (HttpRequestException)
            {
            }
        }

        _discovery = await ReadDiscoveryAsync(cancellationToken) ?? throw new LiveHostNotRunningException();
        return await SendAsync(_discovery, method, path, body, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(DiscoveryFileContents discovery, HttpMethod method, string path, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        using var content = new ReadOnlyMemoryContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var request = new HttpRequestMessage(method, $"http://127.0.0.1:{discovery.Port}{path}");
        if (method != HttpMethod.Get)
        {
            request.Content = content;
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", discovery.CliToken);
        return await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }

    private async Task<LiveResponse> ReadAsync(HttpResponseMessage response, bool failOnError, CancellationToken cancellationToken)
    {
        if (response.StatusCode is HttpStatusCode.Accepted or HttpStatusCode.NoContent)
        {
            return new LiveResponse(response.StatusCode, null);
        }

        var body = pool.Rent<byte>(ReadSize);
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            while (await stream.ReadAsync(body.GetMemory(ReadSize), cancellationToken) is var read and > 0)
            {
                body.Advance(read);
            }

            if (failOnError && !response.IsSuccessStatusCode)
            {
                throw LiveRequestFailedException.From((int)response.StatusCode, LiveErrorKinds.Of(response.StatusCode), body.Written);
            }

            return new LiveResponse(response.StatusCode, body);
        }
        catch
        {
            body.Dispose();
            throw;
        }
    }

    private async Task<DiscoveryFileContents?> ReadDiscoveryAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var file = File.OpenRead(directories.DiscoveryFile);
            return await JsonSerializer.DeserializeAsync(file, ContractsJsonContext.Default.DiscoveryFileContents, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
