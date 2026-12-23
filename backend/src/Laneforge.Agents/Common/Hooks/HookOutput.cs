using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Laneforge.Agents.Common.Hooks;

internal static class HookOutput
{
    private static readonly JsonWriterOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static bool Write<TState>(IBufferWriter<byte> output, TState state, Func<Utf8JsonWriter, TState, bool> write)
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        bool written;
        using (var writer = new Utf8JsonWriter(buffer, Options))
        {
            written = write(writer, state);
        }

        if (written)
        {
            output.Write(buffer.WrittenSpan);
        }

        return written;
    }

    public static void WriteBlock(IBufferWriter<byte> output, string reason)
    {
        using var writer = new Utf8JsonWriter(output, Options);
        writer.WriteStartObject();
        writer.WriteString("decision"u8, "block"u8);
        writer.WriteString("reason"u8, reason);
        writer.WriteEndObject();
    }

    public static void WriteText(IBufferWriter<byte> output, string text) => Encoding.UTF8.GetBytes(text, output);

    public static void WriteSessionStartContext(IBufferWriter<byte> output, string context)
    {
        using var writer = new Utf8JsonWriter(output, Options);
        writer.WriteStartObject();
        writer.WriteStartObject("hookSpecificOutput"u8);
        writer.WriteString("hookEventName"u8, "SessionStart"u8);
        writer.WriteString("additionalContext"u8, context);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }
}
