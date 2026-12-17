using System.Security.Cryptography;
using System.Text;

namespace Laneforge.Agents.Codex.AppServer;

internal static class CodexWebSocketHandshake
{
    private const int MaxHeaderBytes = 8 * 1024;
    private const string Magic = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

    public static async Task RunAsync(Stream stream, CancellationToken cancellationToken)
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        var request = Encoding.ASCII.GetBytes(
            "GET / HTTP/1.1\r\nHost: localhost\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
            + $"Sec-WebSocket-Key: {key}\r\nSec-WebSocket-Version: 13\r\n\r\n");
        await stream.WriteAsync(request, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        var header = await ReadHeaderAsync(stream, cancellationToken);
        if (!header.StartsWith("HTTP/1.1 101", StringComparison.Ordinal))
        {
            throw new IOException("The Codex daemon refused the WebSocket upgrade.");
        }

        if (!string.Equals(Accept(header), Expected(key), StringComparison.Ordinal))
        {
            throw new IOException("The Codex daemon answered the WebSocket upgrade with a wrong key.");
        }
    }

    public static string Expected(string key) =>
        Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + Magic)));

    private static string? Accept(string header)
    {
        foreach (var range in header.AsSpan().Split("\r\n"))
        {
            var line = header.AsSpan()[range];
            var colon = line.IndexOf(':');
            if (colon > 0 && line[..colon].Trim().Equals("Sec-WebSocket-Accept", StringComparison.OrdinalIgnoreCase))
            {
                return line[(colon + 1)..].Trim().ToString();
            }
        }

        return null;
    }

    private static async Task<string> ReadHeaderAsync(Stream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaxHeaderBytes];
        var length = 0;
        while (length < MaxHeaderBytes)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length, 1), cancellationToken);
            if (read == 0)
            {
                throw new IOException("The Codex daemon closed the connection during the WebSocket upgrade.");
            }

            length++;
            if (length >= 4 && buffer.AsSpan(length - 4, 4).SequenceEqual("\r\n\r\n"u8))
            {
                return Encoding.ASCII.GetString(buffer, 0, length);
            }
        }

        throw new IOException("The Codex daemon sent a WebSocket upgrade header that is too large.");
    }
}
