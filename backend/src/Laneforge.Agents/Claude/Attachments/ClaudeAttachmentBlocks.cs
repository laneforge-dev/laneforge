using System.Text.Json;
using Laneforge.Agents.Common.Attachments;

namespace Laneforge.Agents.Claude.Attachments;

internal static class ClaudeAttachmentBlocks
{
    public static async Task WriteAsync(Utf8JsonWriter writer, AgentAttachment attachment, IBufferPool pool, CancellationToken cancellationToken)
    {
        using var bytes = pool.Rent<byte>((int)Math.Min(Math.Max(attachment.Size, 1), int.MaxValue));
        await using (var stream = new FileStream(attachment.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            while (true)
            {
                var memory = bytes.GetMemory(64 * 1024);
                var read = await stream.ReadAsync(memory, cancellationToken);
                if (read == 0)
                {
                    break;
                }

                bytes.Advance(read);
            }
        }

        var pdf = AttachmentMediaTypes.IsPdf(attachment.MediaType);
        writer.WriteStartObject();
        writer.WriteString("type"u8, pdf ? "document"u8 : "image"u8);
        writer.WriteStartObject("source"u8);
        writer.WriteString("type"u8, "base64"u8);
        writer.WriteString("media_type"u8, attachment.MediaType);
        writer.WriteBase64String("data"u8, bytes.WrittenSpan);
        writer.WriteEndObject();
        if (pdf)
        {
            writer.WriteString("title"u8, attachment.Name);
        }

        writer.WriteEndObject();
    }
}
