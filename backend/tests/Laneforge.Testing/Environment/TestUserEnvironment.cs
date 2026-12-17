using System.Collections;
using Laneforge.Common.Abstraction.Environment;

namespace Laneforge.Testing.Environment;

public sealed class TestUserEnvironment : IUserEnvironment
{
    private const string LaneforgePrefix = "LANEFORGE_";

    private static readonly HashSet<string> UserVariables = new(StringComparer.OrdinalIgnoreCase)
    {
        "HOME", "USERPROFILE", "APPDATA", "LOCALAPPDATA", "CODEX_HOME", "CLAUDE_CONFIG_DIR"
    };

    private readonly Dictionary<string, string?> _variables = new(
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    public TestUserEnvironment(string root)
    {
        Home = Path.Combine(root, "home");
        ApplicationData = Path.Combine(root, "app-data");
        LocalApplicationData = Path.Combine(root, "local-app-data");
        Directory.CreateDirectory(Home);
        foreach (DictionaryEntry entry in System.Environment.GetEnvironmentVariables())
        {
            var name = (string)entry.Key;
            if (!UserVariables.Contains(name) && !name.StartsWith(LaneforgePrefix, StringComparison.OrdinalIgnoreCase))
            {
                _variables[name] = entry.Value as string;
            }
        }
    }

    public string Home { get; }

    public string ApplicationData { get; }

    public string LocalApplicationData { get; }

    public string? Variable(string name) => _variables.GetValueOrDefault(name);

    public IReadOnlyDictionary<string, string?> Variables() => _variables;

    public string FreshPath() => Variable("PATH") ?? string.Empty;

    public TestUserEnvironment With(string name, string? value)
    {
        _variables[name] = value;
        return this;
    }
}
