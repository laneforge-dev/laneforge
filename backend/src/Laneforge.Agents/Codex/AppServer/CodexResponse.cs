using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Laneforge.Agents.Codex.AppServer;

internal sealed class CodexResponse(CodexEnvelope envelope, IPooledBuffer<byte> message) : IDisposable
{
    public ReadOnlySpan<byte> Result => envelope.Body.Equals(default(Range)) ? [] : message.WrittenSpan[envelope.Body];

    public T? Read<T>(JsonTypeInfo<T> typeInfo) where T : class
    {
        var result = Result;
        if (result.Length == 0 || result[0] != (byte)'{')
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(result, typeInfo);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Dispose() => message.Dispose();
}
