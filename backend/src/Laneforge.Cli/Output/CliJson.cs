using System.Text.Json.Serialization.Metadata;
using Laneforge.Contracts.Json;

namespace Laneforge.Cli.Output;

internal static class CliJson
{
    public static JsonTypeInfo<T> TypeInfo<T>() =>
        (CliJsonContext.Default.GetTypeInfo(typeof(T)) ?? ContractsJsonContext.Default.GetTypeInfo(typeof(T))) as JsonTypeInfo<T>
        ?? throw new InvalidOperationException($"'{typeof(T)}' has no JSON type info.");

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, TypeInfo<T>());
}
