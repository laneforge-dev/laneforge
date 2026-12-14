using System.Text;
using Laneforge.Agents.Codex.AppServer;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexWebSocketHandshakeTests
{
    [Fact]
    public void Accept_key_follows_rfc_6455() =>
        CodexWebSocketHandshake.Expected("dGhlIHNhbXBsZSBub25jZQ==").Should().Be("s3pPLMBiTxaQ9kYGzzhZRbK+xOo=");

    [Fact]
    public async Task Non_101_answer_is_refused()
    {
        var stream = new ScriptedDuplexStream(Encoding.ASCII.GetBytes("HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\n\r\n"));

        var act = () => CodexWebSocketHandshake.RunAsync(stream, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<IOException>();
        Encoding.ASCII.GetString(stream.Written.ToArray()).Should().StartWith("GET / HTTP/1.1\r\n").And.Contain("Upgrade: websocket");
    }

    [Fact]
    public async Task Wrong_accept_key_is_refused()
    {
        var stream = new ScriptedDuplexStream(Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nSec-WebSocket-Accept: wrong\r\n\r\n"));

        var act = () => CodexWebSocketHandshake.RunAsync(stream, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<IOException>();
    }
}
