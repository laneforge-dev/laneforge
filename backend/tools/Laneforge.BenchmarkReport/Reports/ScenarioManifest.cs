using System.Text.Json;

namespace Laneforge.BenchmarkReport.Reports;

internal sealed class ScenarioManifest
{
    public const string FileName = "manifest.json";

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private readonly Dictionary<string, ClassManifest> _classes;

    public ScenarioManifest(IEnumerable<ClassManifest> classes) =>
        _classes = classes.ToDictionary(manifest => manifest.Class, StringComparer.Ordinal);

    public static ScenarioManifest Empty { get; } = new([]);

    public static ScenarioManifest Read(string artifactsPath)
    {
        var path = Path.Combine(artifactsPath, FileName);
        return File.Exists(path) ? Parse(File.ReadAllText(path)) : Empty;
    }

    public static ScenarioManifest Parse(string json) =>
        new(JsonSerializer.Deserialize<List<ClassManifest>>(json, Options) ?? []);

    public ClassManifest? Find(string className) => _classes.GetValueOrDefault(className);

    public int? NewInIssue(ScenarioKey key)
    {
        var manifest = Find(key.Class);
        if (manifest is null)
        {
            return null;
        }

        return manifest.NewMethods.TryGetValue(key.Method, out var issue) ? issue : manifest.NewInIssue;
    }
}
