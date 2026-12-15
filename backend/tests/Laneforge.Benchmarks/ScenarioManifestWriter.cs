using System.Reflection;
using System.Text.Json;
using BenchmarkDotNet.Attributes;

namespace Laneforge.Benchmarks;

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
            var scenario = type.GetCustomAttribute<ScenarioAttribute>();
            writer.WriteStartObject();
            writer.WriteString("class", type.Name);
            writer.WriteString("title", scenario?.Title ?? type.Name);
            writer.WriteString("code", scenario?.Code ?? "");
            writer.WriteNumber("issue", scenario?.Issue ?? 0);
            writer.WriteString("branch", scenario?.Branch ?? "");
            writer.WriteString("input", scenario?.Input ?? "");
            if (type.GetCustomAttribute<NewInIssueAttribute>() is { } newClass)
            {
                writer.WriteNumber("newInIssue", newClass.Issue);
            }
            else
            {
                writer.WriteNull("newInIssue");
            }

            writer.WriteStartObject("newMethods");
            foreach (var method in type.GetMethods())
            {
                if (method.GetCustomAttribute<BenchmarkAttribute>() is not null && method.GetCustomAttribute<NewInIssueAttribute>() is { } newMethod)
                {
                    writer.WriteNumber(method.Name, newMethod.Issue);
                }
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static bool IsBenchmark(Type type) => !type.IsAbstract && type.IsSubclassOf(typeof(BenchmarkBase));
}
