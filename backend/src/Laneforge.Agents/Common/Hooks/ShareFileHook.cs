using System.Buffers;
using System.Text.Json;

namespace Laneforge.Agents.Common.Hooks;

internal static class ShareFileHook
{
    public const string FailedMessage = "Laneforge could not share the file.";

    public static AgentHookRequest Parse(AgentId agent, ReadOnlyMemory<byte> payload)
    {
        if (!JsonLine.TryRead(payload.Span, HooksJsonContext.Default.ShareFilePayloadJson, out var share))
        {
            throw new AgentHookPayloadException(agent, AgentHookKind.ShareFile, "The hook payload is not a JSON object.");
        }

        if (share.SessionId is not { Length: > 0 } sessionId)
        {
            return new IgnoredHookRequest(AgentHookKind.ShareFile, payload);
        }

        if (share.Path is not { } path || string.IsNullOrWhiteSpace(path))
        {
            throw new AgentHookPayloadException(agent, AgentHookKind.ShareFile, "path is required.");
        }

        return new ShareFileHookRequest(sessionId, share.Cwd, path, share.Caption is { Length: > 0 } caption ? caption : null, payload);
    }

    public static void Format(AgentHookResult result, IBufferWriter<byte> output)
    {
        switch (result)
        {
            case AnswerHookResult { ShareFile: { MediaId: { } mediaId } }:
                ShareFileTool.WriteResult(output, ShareFileTool.SharedText, mediaId);
                break;
            case AnswerHookResult { ShareFile: { Error: { Length: > 0 } error } }:
                ShareFileTool.WriteResult(output, error, null);
                break;
            default:
                ShareFileTool.WriteResult(output, FailedMessage, null);
                break;
        }
    }

    public static void WritePayload(IBufferWriter<byte> output, string? sessionId, string? cwd, string path, string? caption, string? toolUseId)
    {
        using var writer = new Utf8JsonWriter(output);
        JsonSerializer.Serialize(writer, new ShareFilePayloadJson(sessionId, cwd, path, caption, toolUseId), HooksJsonContext.Default.ShareFilePayloadJson);
    }
}
