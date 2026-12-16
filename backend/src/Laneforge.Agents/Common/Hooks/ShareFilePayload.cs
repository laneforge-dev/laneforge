using System.Buffers;
using System.Text.Json;

namespace Laneforge.Agents.Common.Hooks;

public static class ShareFilePayload
{
    public static void Write(IBufferWriter<byte> output, string? sessionId, string? cwd, string path, string? caption, string? toolUseId)
    {
        using var writer = new Utf8JsonWriter(output);
        JsonSerializer.Serialize(writer, new ShareFilePayloadJson(sessionId, cwd, path, caption, toolUseId), HooksJsonContext.Default.ShareFilePayloadJson);
    }
}
