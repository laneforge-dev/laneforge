using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Laneforge.Common.Json;

public static class JsonLine
{
    public static bool TryRead<T>(
        ReadOnlySpan<byte> line,
        JsonTypeInfo<T> typeInfo,
        [NotNullWhen(true)] out T? value) where T : class
    {
        var trimmed = Trim(line);
        if (!LooksLikeObject(trimmed))
        {
            value = null;
            return false;
        }

        try
        {
            value = JsonSerializer.Deserialize(trimmed, typeInfo);
            return value is not null;
        }
        catch (JsonException)
        {
            value = null;
            return false;
        }
    }

    public static ReadOnlySpan<byte> Trim(ReadOnlySpan<byte> line)
    {
        var start = 0;
        var end = line.Length;
        while (start < end && IsWhitespace(line[start]))
        {
            start++;
        }

        while (end > start && IsWhitespace(line[end - 1]))
        {
            end--;
        }

        return line[start..end];
    }

    public static bool LooksLikeObject(ReadOnlySpan<byte> line)
    {
        var trimmed = Trim(line);
        return trimmed.Length >= 2 && trimmed[0] == (byte)'{' && trimmed[^1] == (byte)'}';
    }

    private static bool IsWhitespace(byte value) => value is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n';
}
