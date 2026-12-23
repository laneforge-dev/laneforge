using System.Text.Json;
using Laneforge.Agents.Claude.Attachments;
using Laneforge.Agents.Claude.Permissions;
using Laneforge.Agents.Common.Messages;

namespace Laneforge.Agents.Claude.Sessions;

internal static class ClaudeMessages
{
    public static async Task<IPooledBuffer<byte>> UserMessageAsync(
        IBufferPool pool, string text, IReadOnlyList<PlannedAttachment> plan, CancellationToken cancellationToken)
    {
        var buffer = pool.Rent<byte>(1024);
        try
        {
            await using var writer = new Utf8JsonWriter(buffer);
            writer.WriteStartObject();
            writer.WriteString("type"u8, "user"u8);
            writer.WriteStartObject("message"u8);
            writer.WriteString("role"u8, "user"u8);
            var prompt = AttachmentPromptText.Compose(text, plan);
            var native = HasNative(plan);
            if (!native)
            {
                writer.WriteString("content"u8, prompt);
            }
            else
            {
                writer.WriteStartArray("content"u8);
                if (prompt.Length > 0)
                {
                    writer.WriteStartObject();
                    writer.WriteString("type"u8, "text"u8);
                    writer.WriteString("text"u8, prompt);
                    writer.WriteEndObject();
                }

                foreach (var planned in plan)
                {
                    if (planned.Delivery == AttachmentDelivery.Native)
                    {
                        await ClaudeAttachmentBlocks.WriteAsync(writer, planned.Attachment, pool, cancellationToken);
                    }
                }

                writer.WriteEndArray();
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
            await writer.FlushAsync(cancellationToken);
            return buffer;
        }
        catch
        {
            buffer.Dispose();
            throw;
        }
    }

    public static IPooledBuffer<byte> InterruptRequest(IBufferPool pool, Guid requestId)
    {
        var buffer = pool.Rent<byte>(128);
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WriteString("type"u8, "control_request"u8);
        writer.WriteString("request_id"u8, requestId.ToString("N"));
        writer.WriteStartObject("request"u8);
        writer.WriteString("subtype"u8, "interrupt"u8);
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.Flush();
        return buffer;
    }

    public static IPooledBuffer<byte> SetModelRequest(IBufferPool pool, Guid requestId, string? model)
    {
        var buffer = pool.Rent<byte>(160);
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WriteString("type"u8, "control_request"u8);
        writer.WriteString("request_id"u8, requestId.ToString("N"));
        writer.WriteStartObject("request"u8);
        writer.WriteString("subtype"u8, "set_model"u8);
        writer.WriteString("model"u8, model is { Length: > 0 } ? model : "default");
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.Flush();
        return buffer;
    }

    public static IPooledBuffer<byte> EffortRequest(IBufferPool pool, Guid requestId, string? effort)
    {
        var buffer = pool.Rent<byte>(192);
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WriteString("type"u8, "control_request"u8);
        writer.WriteString("request_id"u8, requestId.ToString("N"));
        writer.WriteStartObject("request"u8);
        writer.WriteString("subtype"u8, "apply_flag_settings"u8);
        writer.WriteStartObject("settings"u8);
        if (effort is { Length: > 0 })
        {
            writer.WriteString("effortLevel"u8, effort);
        }
        else
        {
            writer.WriteNull("effortLevel"u8);
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.Flush();
        return buffer;
    }

    public static IPooledBuffer<byte> PermissionResponse(IBufferPool pool, string requestId, ClaudePendingPermission pending, PendingInputAnswer answer)
    {
        var buffer = pool.Rent<byte>(256 + pending.Input.Length + pending.Suggestions.Length);
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WriteString("type"u8, "control_response"u8);
        writer.WriteStartObject("response"u8);
        writer.WriteString("subtype"u8, "success"u8);
        writer.WriteString("request_id"u8, requestId);
        writer.WritePropertyName("response"u8);
        ClaudePermissions.WriteResult(writer, ClaudePermissionChannel.Stdio, pending.Kind, pending.Input.Span, pending.Suggestions.Span, answer);
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.Flush();
        return buffer;
    }

    private static bool HasNative(IReadOnlyList<PlannedAttachment> plan)
    {
        foreach (var planned in plan)
        {
            if (planned.Delivery == AttachmentDelivery.Native)
            {
                return true;
            }
        }

        return false;
    }
}
