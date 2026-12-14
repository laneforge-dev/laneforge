using Laneforge.Agents.Codex.Parsing;

namespace Laneforge.Agents.Codex.AppServer;

internal sealed class CodexRpcException(int? code, string message, Exception? inner = null)
    : AgentProtocolException(CodexAgent.Id, message, inner)
{
    public int? Code { get; } = code;

    public static CodexRpcException From(CodexEnvelope envelope, ReadOnlySpan<byte> message)
    {
        var body = envelope.Body.Equals(default(Range)) ? [] : message[envelope.Body];
        var text = JsonLine.TryRead(body, CodexJsonContext.Default.CodexError, out var error) && error.Message is { Length: > 0 } errorMessage
            ? errorMessage
            : "Codex returned an error.";
        return new CodexRpcException(envelope.ErrorCode, text);
    }
}
