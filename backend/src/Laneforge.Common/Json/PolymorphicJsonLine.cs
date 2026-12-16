using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Laneforge.Common.Json;

public sealed class PolymorphicJsonLine<T> where T : class
{
    private const int UnknownKind = -1;

    private readonly JsonTypeInfo<T> _root;
    private readonly byte[] _discriminatorProperty;
    private readonly byte[][] _discriminators;
    private readonly JsonTypeInfo[] _derived;

    public PolymorphicJsonLine(JsonTypeInfo<T> root)
    {
        var polymorphism = root.PolymorphismOptions
                           ?? throw new ArgumentException($"{typeof(T).Name} is not a polymorphic type.", nameof(root));
        var derived = polymorphism.DerivedTypes.Where(static type => type.TypeDiscriminator is string).ToArray();
        _root = root;
        _discriminatorProperty = Encoding.UTF8.GetBytes(polymorphism.TypeDiscriminatorPropertyName);
        _discriminators = [.. derived.Select(static type => Encoding.UTF8.GetBytes((string)type.TypeDiscriminator!))];
        _derived = [.. derived.Select(type => root.Options.GetTypeInfo(type.DerivedType))];
    }

    public bool TryRead(ReadOnlySpan<byte> line, [NotNullWhen(true)] out T? value)
    {
        var trimmed = JsonLine.Trim(line);
        if (!JsonLine.LooksLikeObject(trimmed))
        {
            value = null;
            return false;
        }

        try
        {
            var kind = FindKind(trimmed);
            value = kind == UnknownKind
                ? JsonSerializer.Deserialize(trimmed, _root)
                : JsonSerializer.Deserialize(trimmed, _derived[kind]) as T;
            return value is not null;
        }
        catch (JsonException)
        {
            value = null;
            return false;
        }
    }

    private int FindKind(ReadOnlySpan<byte> json)
    {
        var reader = new Utf8JsonReader(json);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            return UnknownKind;
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var isDiscriminator = reader.ValueTextEquals(_discriminatorProperty);
            reader.Read();
            if (isDiscriminator)
            {
                return reader.TokenType == JsonTokenType.String ? IndexOf(ref reader) : UnknownKind;
            }

            reader.Skip();
        }

        return UnknownKind;
    }

    private int IndexOf(ref Utf8JsonReader reader)
    {
        for (var index = 0; index < _discriminators.Length; index++)
        {
            if (reader.ValueTextEquals(_discriminators[index]))
            {
                return index;
            }
        }

        return UnknownKind;
    }
}
