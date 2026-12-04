using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.ClaudeCode.Protocol.Content;

internal sealed class ClaudeToolResultContentConverter : JsonConverter<ClaudeToolResultContent>
{
    public override ClaudeToolResultContent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return new ClaudeToolResultContent(reader.GetString(), null);
            case JsonTokenType.StartArray:
                return new ClaudeToolResultContent(
                    null,
                    JsonSerializer.Deserialize(ref reader, ClaudeCodeJsonContext.Default.IReadOnlyListClaudeToolResultPart) ?? []);
            default:
                reader.Skip();
                return new ClaudeToolResultContent(null, null);
        }
    }

    public override void Write(Utf8JsonWriter writer, ClaudeToolResultContent value, JsonSerializerOptions options)
    {
        if (value.Parts is not null)
        {
            JsonSerializer.Serialize(writer, value.Parts, ClaudeCodeJsonContext.Default.IReadOnlyListClaudeToolResultPart);
        }
        else
        {
            writer.WriteStringValue(value.Text);
        }
    }
}
