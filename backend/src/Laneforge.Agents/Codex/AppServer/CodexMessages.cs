using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Laneforge.Agents.Codex.Protocol.Requests;
using Laneforge.Agents.Common.Messages;

namespace Laneforge.Agents.Codex.AppServer;

internal static class CodexMessages
{
    public static readonly InitializeParams ClientInfo = new(new ClientInfo("laneforge", "Laneforge", "0.1.0"));

    public static IPooledBuffer<byte> Request<TParams>(IBufferPool pool, long id, string method, TParams parameters, JsonTypeInfo<TParams> typeInfo)
    {
        var buffer = pool.Rent<byte>(512);
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WriteNumber("id"u8, id);
        writer.WriteString("method"u8, method);
        writer.WritePropertyName("params"u8);
        JsonSerializer.Serialize(writer, parameters, typeInfo);
        writer.WriteEndObject();
        writer.Flush();
        return buffer;
    }

    public static IPooledBuffer<byte> Notification(IBufferPool pool, string method)
    {
        var buffer = pool.Rent<byte>(64);
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WriteString("method"u8, method);
        writer.WriteEndObject();
        writer.Flush();
        return buffer;
    }

    public static IPooledBuffer<byte> Reply(IBufferPool pool, CodexRequestId id, CodexReply reply)
    {
        var buffer = pool.Rent<byte>(128);
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WritePropertyName("id"u8);
        writer.WriteRawValue(id.Raw, skipInputValidation: true);
        switch (reply)
        {
            case CodexReplyDecision decision:
                writer.WriteStartObject("result"u8);
                writer.WriteString("decision"u8, decision.Decision);
                writer.WriteEndObject();
                break;
            case CodexReplyError error:
                writer.WriteStartObject("error"u8);
                writer.WriteNumber("code"u8, error.Code);
                writer.WriteString("message"u8, error.Message);
                writer.WriteEndObject();
                break;
        }

        writer.WriteEndObject();
        writer.Flush();
        return buffer;
    }

    public static ThreadParams ThreadStart(AgentSessionOptions options) => Thread(null, options);

    public static ThreadParams ThreadResume(string threadId, AgentSessionOptions options) => Thread(threadId, options);

    public static ThreadParams ThreadFork(string threadId, AgentSessionOptions options) => Thread(threadId, options);

    public static TurnStartParams TurnStart(string threadId, string text, IReadOnlyList<PlannedAttachment> plan, string? model = null, string? effort = null)
    {
        var prompt = AttachmentPromptText.Compose(text, plan);
        var inputs = new List<TurnInput>(plan.Count + 1);
        var hasImages = false;
        foreach (var planned in plan)
        {
            hasImages |= planned.Delivery == AttachmentDelivery.Native;
        }

        if (prompt.Length > 0 || !hasImages)
        {
            inputs.Add(new TurnInputText(prompt));
        }

        foreach (var planned in plan)
        {
            if (planned.Delivery == AttachmentDelivery.Native)
            {
                inputs.Add(new TurnInputLocalImage(planned.Attachment.Path));
            }
        }

        return new TurnStartParams(threadId, inputs, model is { Length: > 0 } ? model : null, effort is { Length: > 0 } ? effort : null);
    }

    private static ThreadParams Thread(string? threadId, AgentSessionOptions options)
    {
        var sandbox = CodexModes.ToSandbox(options.Mode);
        return new ThreadParams(threadId, options.WorkingDirectory, sandbox.Sandbox, sandbox.ApprovalPolicy, options.Model is { Length: > 0 } model ? model : null);
    }
}
