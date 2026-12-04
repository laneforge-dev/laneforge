using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

internal sealed class ClaudeMessageContentConverter : JsonConverter<ClaudeMessageContent>
{
    public override ClaudeMessageContent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return new ClaudeMessageContent(reader.GetString(), null);
            case JsonTokenType.StartArray:
                return new ClaudeMessageContent(
                    null,
                    JsonSerializer.Deserialize(ref reader, ClaudeCodeJsonContext.Default.IReadOnlyListClaudeContentBlock) ?? []);
            default:
                reader.Skip();
                return new ClaudeMessageContent(null, null);
        }
    }

    public override void Write(Utf8JsonWriter writer, ClaudeMessageContent value, JsonSerializerOptions options)
    {
        if (value.Blocks is not null)
        {
            JsonSerializer.Serialize(writer, value.Blocks, ClaudeCodeJsonContext.Default.IReadOnlyListClaudeContentBlock);
        }
        else
        {
            writer.WriteStringValue(value.Text);
        }
    }
}
