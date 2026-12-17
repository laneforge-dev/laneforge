namespace Laneforge.Agents.Codex.AppServer;

internal sealed class CodexIncoming(CodexEnvelope envelope, IPooledBuffer<byte> message) : IDisposable
{
    public CodexEnvelope Envelope => envelope;

    public ReadOnlySpan<byte> Body => envelope.Body.Equals(default(Range)) ? [] : message.WrittenSpan[envelope.Body];

    public string MethodName() => CodexMethods.ReadName(message.WrittenSpan);

    public void Dispose() => message.Dispose();
}
