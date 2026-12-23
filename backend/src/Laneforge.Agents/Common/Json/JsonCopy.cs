using System.Text.Json;

namespace Laneforge.Agents.Common.Json;

internal static class JsonCopy
{
    public static void WritePropertiesExcept(Utf8JsonWriter writer, ReadOnlySpan<byte> json, ReadOnlySpan<byte> excluded)
    {
        if (json.IsEmpty)
        {
            return;
        }

        var reader = new Utf8JsonReader(json);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            return;
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var skip = reader.ValueTextEquals(excluded);
            var name = reader.HasValueSequence || reader.ValueIsEscaped ? null : reader.ValueSpan.ToArray();
            var nameText = name is null ? reader.GetString() : null;
            reader.Read();
            var start = (int)reader.TokenStartIndex;
            reader.Skip();
            var end = (int)reader.BytesConsumed;
            if (skip)
            {
                continue;
            }

            if (name is not null)
            {
                writer.WritePropertyName(name);
            }
            else
            {
                writer.WritePropertyName(nameText!);
            }

            writer.WriteRawValue(json[start..end], skipInputValidation: true);
        }
    }

    public static void WriteRawOrNull(Utf8JsonWriter writer, ReadOnlySpan<byte> json)
    {
        if (json.IsEmpty)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteRawValue(json, skipInputValidation: true);
    }

    public static ReadOnlyMemory<byte> Raw(JsonElement element) =>
        element.ValueKind == JsonValueKind.Undefined ? ReadOnlyMemory<byte>.Empty : JsonSerializer.SerializeToUtf8Bytes(element, JsonElementContext.Default.JsonElement);
}
