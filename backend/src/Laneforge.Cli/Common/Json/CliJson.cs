using System.Text.Json.Serialization.Metadata;

namespace Laneforge.Cli.Common.Json;

internal static class CliJson
{
    public static JsonTypeInfo<T> TypeInfo<T>() =>
        CliJsonContext.Default.GetTypeInfo(typeof(T)) as JsonTypeInfo<T>
        ?? throw new InvalidOperationException($"'{typeof(T)}' is not registered in {nameof(CliJsonContext)}.");

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, TypeInfo<T>());
}
