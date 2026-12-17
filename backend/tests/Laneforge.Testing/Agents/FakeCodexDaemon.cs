using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text.Json;

namespace Laneforge.Testing.Agents;

public sealed class FakeCodexDaemon : IAsyncDisposable
{
    private readonly Socket _listener;
    private readonly CancellationTokenSource _stopping = new();
    private readonly ConcurrentQueue<string> _requests = new();
    private readonly ConcurrentQueue<string> _configWrites = new();
    private readonly ConcurrentQueue<FakeCodexDaemonTurn> _turns = new();
    private readonly ConcurrentDictionary<string, bool> _loaded = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, bool> _activeTurns = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<FakeCodexDaemonConnection, ConcurrentDictionary<string, bool>> _connections = new();
    private readonly Task _accepting;
    private int _threads;
    private int _turnCount;

    private FakeCodexDaemon(string codexHome, string cliVersion, string appServerVersion, bool signedIn, bool hooksExecutable)
    {
        SignedIn = signedIn;
        HooksExecutable = hooksExecutable;
        var controlDirectory = Path.Combine(codexHome, "app-server-control");
        Directory.CreateDirectory(controlDirectory);
        SocketPath = Path.Combine(controlDirectory, "app-server-control.sock");
        _listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        _listener.Bind(new UnixDomainSocketEndPoint(SocketPath));
        _listener.Listen(16);
        FakeCodexDaemonFiles.WriteStatus(codexHome,
            $$$$$"""{"status":"running","cliVersion":"{{{{{cliVersion}}}}}","appServerVersion":"{{{{{appServerVersion}}}}}","socketPath":"{{{{{JsonEncodedText.Encode(SocketPath)}}}}}"}""");
        _accepting = Task.Run(AcceptLoopAsync);
    }

    public string SocketPath { get; }

    public bool SignedIn { get; }

    public bool HooksExecutable { get; }

    public IReadOnlyList<string> Requests => _requests.ToArray();

    public IReadOnlyList<string> ConfigWrites => _configWrites.ToArray();

    public IReadOnlyList<FakeCodexDaemonTurn> Turns => _turns.ToArray();

    public IReadOnlyCollection<string> LoadedThreads => _loaded.Keys.ToArray();

    public static FakeCodexDaemon Start(
        string codexHome, string cliVersion = "0.177.1", string appServerVersion = "0.177.1", bool signedIn = true, bool hooksExecutable = true) =>
        new(codexHome, cliVersion, appServerVersion, signedIn, hooksExecutable);

    public void LoadThread(string threadId) => _loaded[threadId] = true;

    public void MarkTurnActive(string threadId) => _activeTurns[threadId] = true;

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _listener.Dispose();
        foreach (var connection in _connections.Keys)
        {
            await connection.DisposeAsync();
        }

        try
        {
            await _accepting;
        }
        catch (OperationCanceledException)
        {
        }

        File.Delete(SocketPath);
        _stopping.Dispose();
    }

    private async Task AcceptLoopAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            Socket socket;
            try
            {
                socket = await _listener.AcceptAsync(_stopping.Token);
            }
            catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }

            _ = Task.Run(() => ServeAsync(new FakeCodexDaemonConnection(socket)));
        }
    }

    private async Task ServeAsync(FakeCodexDaemonConnection connection)
    {
        var token = _stopping.Token;
        try
        {
            await connection.AcceptAsync(token);
            _connections[connection] = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);
            while (await connection.ReceiveAsync(token) is { } message)
            {
                await HandleAsync(connection, message, token);
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or SocketException)
        {
        }
        finally
        {
            _connections.TryRemove(connection, out _);
            await connection.DisposeAsync();
        }
    }

    private async Task HandleAsync(FakeCodexDaemonConnection connection, string message, CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(message);
        var root = document.RootElement;
        if (!root.TryGetProperty("method", out var methodElement) || methodElement.GetString() is not { } method)
        {
            return;
        }

        _requests.Enqueue(method);
        if (!root.TryGetProperty("id", out var idElement))
        {
            return;
        }

        var id = idElement.GetRawText();
        var parameters = root.TryGetProperty("params", out var parametersElement) ? parametersElement : default;
        switch (method)
        {
            case "initialize":
                await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{"userAgent":"fake-daemon","codexHome":"/tmp","platformFamily":"unix","platformOs":"macos"}}""", cancellationToken);
                break;
            case "account/read":
                await connection.SendAsync(SignedIn
                    ? $$$$$"""{"id":{{{{{id}}}}},"result":{"account":{"type":"chatgpt"},"requiresOpenaiAuth":true}}"""
                    : $$$$$"""{"id":{{{{{id}}}}},"result":{"account":null,"requiresOpenaiAuth":true}}""", cancellationToken);
                break;
            case "account/rateLimits/read":
                await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{"ordinaryUsageAllowed":true,"rateLimits":{"limitId":"codex","primary":{"usedPercent":10,"windowDurationMins":300,"resetsAt":1796673662},"secondary":null,"credits":null,"planType":"plus"},"rateLimitsByLimitId":{},"rateLimitResetCredits":null,"accountId":"fake-account","rateLimitUpsell":null}}""", cancellationToken);
                break;
            case "thread/start":
                await OpenThreadAsync(connection, id, $"daemon-thread-{Interlocked.Increment(ref _threads)}", cancellationToken);
                break;
            case "thread/resume":
                await OpenThreadAsync(connection, id, Text(parameters, "threadId"), cancellationToken);
                break;
            case "thread/fork":
                await OpenThreadAsync(connection, id, "forked-" + Text(parameters, "threadId"), cancellationToken);
                break;
            case "thread/unsubscribe":
                _connections.GetValueOrDefault(connection)?.TryRemove(Text(parameters, "threadId"), out _);
                await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{"status":"unsubscribed"}}""", cancellationToken);
                break;
            case "thread/loaded/list":
                await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{"data":{{{{{JsonSerializer.Serialize(LoadedThreads.ToArray())}}}}}}}""", cancellationToken);
                break;
            case "turn/start":
                await StartTurnAsync(connection, id, parameters, cancellationToken);
                break;
            case "turn/interrupt":
                await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{}}""", cancellationToken);
                break;
            case "thread/delete":
                await DeleteThreadAsync(connection, id, Text(parameters, "threadId"), cancellationToken);
                break;
            case "config/batchWrite":
                _configWrites.Enqueue(message);
                await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{"status":"ok","filePath":"/tmp/config.toml","overriddenMetadata":null}}""", cancellationToken);
                break;
            case "hooks/list":
                await connection.SendAsync(HooksExecutable
                    ? $$$$$"""{"id":{{{{{id}}}}},"result":{"data":[{"hooks":[],"warnings":[],"errors":[]}]}}"""
                    : $$$$$"""{"id":{{{{{id}}}}},"result":{"data":[{"hooks":[],"warnings":[],"errors":["Hook failed: Access is denied (os error 5)"]}]}}""", cancellationToken);
                break;
            default:
                await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32601,"message":"method not found: {{{{{method}}}}}"}}""", cancellationToken);
                break;
        }
    }

    private async Task OpenThreadAsync(FakeCodexDaemonConnection connection, string id, string thread, CancellationToken cancellationToken)
    {
        _loaded[thread] = true;
        _connections.GetValueOrDefault(connection)?.TryAdd(thread, true);
        await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{"model":"gpt-5-codex","thread":{"id":"{{{{{thread}}}}}","cwd":"/repo"}}}""", cancellationToken);
    }

    private async Task DeleteThreadAsync(FakeCodexDaemonConnection connection, string id, string thread, CancellationToken cancellationToken)
    {
        if (_activeTurns.ContainsKey(thread))
        {
            await connection.SendAsync(
                $$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32600,"message":"thread {{{{{thread}}}}} already has an active writer"}}""", cancellationToken);
            return;
        }

        _loaded.TryRemove(thread, out _);
        foreach (var subscriptions in _connections.Values)
        {
            subscriptions.TryRemove(thread, out _);
        }

        await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{}}""", cancellationToken);
    }

    private async Task StartTurnAsync(FakeCodexDaemonConnection connection, string id, JsonElement parameters, CancellationToken cancellationToken)
    {
        var thread = Text(parameters, "threadId");
        if (_activeTurns.ContainsKey(thread))
        {
            await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"error":{"code":-32600,"message":"turn already active for thread {{{{{thread}}}}}"}}""", cancellationToken);
            return;
        }

        var text = string.Empty;
        var images = 0;
        if (parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("input", out var input) && input.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in input.EnumerateArray())
            {
                switch (Text(item, "type"))
                {
                    case "text":
                        text = Text(item, "text");
                        break;
                    case "localImage":
                        images++;
                        break;
                }
            }
        }

        _turns.Enqueue(new FakeCodexDaemonTurn(thread, text, images));
        var turn = $"turn-{Interlocked.Increment(ref _turnCount)}";
        await connection.SendAsync($$$$$"""{"id":{{{{{id}}}}},"result":{"turn":{"id":"{{{{{turn}}}}}","status":"inProgress"}}}""", cancellationToken);
        foreach (var other in _connections.Keys)
        {
            await other.SendAsync($$$$$"""{"method":"thread/status/changed","params":{"threadId":"{{{{{thread}}}}}","status":{"type":"active"}}}""", cancellationToken);
        }

        var echo = JsonEncodedText.Encode("echo: " + text);
        foreach (var (subscriber, threads) in _connections)
        {
            if (!threads.ContainsKey(thread))
            {
                continue;
            }

            await subscriber.SendAsync($$$$$"""{"method":"turn/started","params":{"threadId":"{{{{{thread}}}}}","turn":{"id":"{{{{{turn}}}}}"}}}""", cancellationToken);
            await subscriber.SendAsync($$$$$"""{"method":"item/completed","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turn}}}}}","item":{"type":"agentMessage","id":"m-{{{{{turn}}}}}","text":"{{{{{echo}}}}}"}}}""", cancellationToken);
            await subscriber.SendAsync($$$$$"""{"method":"thread/tokenUsage/updated","params":{"threadId":"{{{{{thread}}}}}","turnId":"{{{{{turn}}}}}","tokenUsage":{"total":{"inputTokens":100,"cachedInputTokens":0,"outputTokens":20,"reasoningOutputTokens":0},"last":{"inputTokens":100},"modelContextWindow":272000}}}""", cancellationToken);
            await subscriber.SendAsync($$$$$"""{"method":"turn/completed","params":{"threadId":"{{{{{thread}}}}}","turn":{"id":"{{{{{turn}}}}}","status":"completed"}}}""", cancellationToken);
        }
    }

    private static string Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : string.Empty;
}
