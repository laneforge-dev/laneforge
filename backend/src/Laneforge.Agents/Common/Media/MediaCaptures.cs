namespace Laneforge.Agents.Common.Media;

internal static class MediaCaptures
{
    public static AgentMediaCapture File(AgentMediaKind kind, AgentMediaSources source, string name, string? mediaType, string? path, int? line = null) =>
        new(kind, source, name, mediaType, ReadOnlyMemory<byte>.Empty, path, null, line);

    public static AgentMediaCapture Bytes(AgentMediaSources source, string name, string? mediaType, ReadOnlyMemory<byte> content, string? caption = null) =>
        new(AgentMediaKind.Image, source, name, mediaType, content, null, caption, null);
}
