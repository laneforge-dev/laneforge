using System.Text;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal sealed class ServerSentEventReader(Stream stream) : IDisposable
{
    private readonly StreamReader _reader = new(stream, Encoding.UTF8);

    public async Task<ServerSentEvent> ReadAsync(CancellationToken cancellationToken)
    {
        var type = "message";
        StringBuilder data = new();
        while (await _reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                if (data.Length > 0)
                {
                    return new ServerSentEvent(type, data.ToString());
                }

                continue;
            }

            if (line.StartsWith("event:", StringComparison.Ordinal))
            {
                type = line["event:".Length..].Trim();
            }
            else if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                if (data.Length > 0)
                {
                    data.Append('\n');
                }

                data.Append(line["data:".Length..].TrimStart());
            }
        }

        throw new EndOfStreamException("The event stream ended.");
    }

    public async Task<ServerSentEvent> ReadUntilAsync(
        Func<ServerSentEvent, bool> predicate,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        while (true)
        {
            var serverEvent = await ReadAsync(timeoutSource.Token);
            if (predicate(serverEvent))
            {
                return serverEvent;
            }
        }
    }

    public void Dispose() => _reader.Dispose();
}
