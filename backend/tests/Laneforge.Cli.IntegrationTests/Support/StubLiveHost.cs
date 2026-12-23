using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Laneforge.Contracts.Discovery;
using Laneforge.Contracts.Json;

namespace Laneforge.Cli.IntegrationTests.Support;

internal sealed class StubLiveHost : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly ConcurrentQueue<(HttpStatusCode Status, string Body)> _responses = new();
    private readonly Func<StubRequest, string>? _answer;

    public StubLiveHost(string discoveryFile, Func<StubRequest, string>? answer = null)
    {
        _answer = answer;
        var port = FreePort();
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        _listener.Start();
        File.WriteAllText(
            discoveryFile,
            JsonSerializer.Serialize(new DiscoveryFileContents(port, "token", Environment.ProcessId), ContractsJsonContext.Default.DiscoveryFileContents));
        _ = ServeAsync();
    }

    public ConcurrentQueue<StubRequest> Requests { get; } = new();

    public void Respond(HttpStatusCode status, string body) => _responses.Enqueue((status, body));

    public void Dispose() => _listener.Close();

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                var context = await _listener.GetContextAsync();
                using var reader = new StreamReader(context.Request.InputStream);
                var request = new StubRequest(context.Request.Url!.AbsolutePath, await reader.ReadToEndAsync(), context.Request.HttpMethod, context.Request.Url.Query);
                Requests.Enqueue(request);
                var (status, body) = _answer is not null
                    ? (HttpStatusCode.OK, _answer(request))
                    : _responses.TryDequeue(out var response) ? response : (HttpStatusCode.NoContent, "");
                context.Response.StatusCode = (int)status;
                await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(body));
                context.Response.Close();
            }
        }
        catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
        {
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
