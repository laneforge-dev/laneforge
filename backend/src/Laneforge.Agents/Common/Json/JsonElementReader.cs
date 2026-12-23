using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Laneforge.Agents.Common.Json;

internal static class JsonElementReader
{
    public static bool TryRead<T>(JsonElement element, JsonTypeInfo<T> typeInfo, [NotNullWhen(true)] out T? value) where T : class
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            value = null;
            return false;
        }

        try
        {
            value = element.Deserialize(typeInfo);
            return value is not null;
        }
        catch (JsonException)
        {
            value = null;
            return false;
        }
    }

    public static string? String(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
