using System.Reflection;
using System.Text.Json;

namespace Laneforge.Benchmarks.Baseline;

internal static class ScenarioManifestWriter
{
    public const string FileName = "manifest.json";

    public static void Write(string artifactsPath)
    {
        Directory.CreateDirectory(artifactsPath);
        using var stream = File.Create(Path.Combine(artifactsPath, FileName));
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartArray();
        foreach (var type in typeof(BenchmarkBase).Assembly.GetTypes().Where(IsBenchmark).OrderBy(type => type.Name, StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString("class", type.Name);
            writer.WriteString("title", type.Name);
            writer.WriteString("code", type.GetCustomAttribute<ScenarioAttribute>()?.Code ?? "");
            writer.WriteNumber("issue", 0);
            writer.WriteString("branch", "bench/baseline");
            writer.WriteString("input", "");
            writer.WriteNull("newInIssue");
            writer.WriteStartObject("newMethods");
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static bool IsBenchmark(Type type) => !type.IsAbstract && type.IsSubclassOf(typeof(BenchmarkBase));
}
