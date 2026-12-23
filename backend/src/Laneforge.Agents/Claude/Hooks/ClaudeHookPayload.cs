using System.Text.Json;

namespace Laneforge.Agents.Claude.Hooks;

internal static class ClaudeHookPayload
{
    public static ReadOnlySpan<byte> ToolInput(ReadOnlySpan<byte> payload) => Property(payload, "tool_input"u8);

    public static ReadOnlySpan<byte> Suggestions(ReadOnlySpan<byte> payload) => Property(payload, "permission_suggestions"u8);

    public static ReadOnlySpan<byte> Property(ReadOnlySpan<byte> payload, ReadOnlySpan<byte> name)
    {
        try
        {
            var reader = new Utf8JsonReader(payload);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return [];
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var matches = reader.ValueTextEquals(name);
                if (!reader.Read())
                {
                    return [];
                }

                var start = (int)reader.TokenStartIndex;
                if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
                {
                    reader.Skip();
                }

                if (matches)
                {
                    return payload[start..(int)reader.BytesConsumed];
                }
            }
        }
        catch (JsonException)
        {
        }

        return [];
    }
}
