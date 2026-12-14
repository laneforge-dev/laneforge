using System.Net.Http.Headers;
using System.Text;
using Laneforge.Contracts.Common;

namespace Laneforge.Testing.Hosting;

public sealed class SseReader : IAsyncDisposable
{
    private readonly HttpClient _http;
    private HttpResponseMessage? _response;
    private StreamReader? _reader;

    internal SseReader(Uri baseAddress, string token, string? lastEventId)
    {
        _http = new HttpClient { BaseAddress = baseAddress, Timeout = Timeout.InfiniteTimeSpan };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        LastEventId = lastEventId;
    }

    private int _comments;

    public string? LastEventId { get; private set; }

    public int Comments => Volatile.Read(ref _comments);

    public HttpResponseMessage? Response => _response;

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await CloseAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Events.Stream.TrimStart('/'));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        if (LastEventId is not null)
        {
            request.Headers.Add("Last-Event-ID", LastEventId);
        }

        _response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        _response.EnsureSuccessStatusCode();
        _reader = new StreamReader(await _response.Content.ReadAsStreamAsync(cancellationToken), Encoding.UTF8);
    }

    public Task ReconnectAsync(CancellationToken cancellationToken) => ConnectAsync(cancellationToken);

    public async Task<SseMessage?> ReadAsync(CancellationToken cancellationToken)
    {
        if (_reader is null)
        {
            await ConnectAsync(cancellationToken);
        }

        string? id = null;
        string? type = null;
        var data = new StringBuilder();
        while (await _reader!.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                if (type is null && data.Length == 0)
                {
                    continue;
                }

                if (id is not null)
                {
                    LastEventId = id;
                }

                return new SseMessage(id, type ?? "message", data.ToString());
            }

            if (line.StartsWith(':'))
            {
                Interlocked.Increment(ref _comments);
                continue;
            }

            var separator = line.IndexOf(':', StringComparison.Ordinal);
            var field = separator < 0 ? line : line[..separator];
            var value = separator < 0 ? "" : line[(separator + 1)..].TrimStart(' ');
            switch (field)
            {
                case "id":
                    id = value;
                    break;
                case "event":
                    type = value;
                    break;
                case "data":
                    if (data.Length > 0)
                    {
                        data.Append('\n');
                    }

                    data.Append(value);
                    break;
            }
        }

        return null;
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync();
        _http.Dispose();
    }

    private ValueTask CloseAsync()
    {
        _reader?.Dispose();
        _reader = null;
        _response?.Dispose();
        _response = null;
        return ValueTask.CompletedTask;
    }
}
