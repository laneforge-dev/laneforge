using System.Collections;

namespace Laneforge.Agents.Claude;

internal static class ClaudeEnvironment
{
    public static IReadOnlyDictionary<string, string?> Clean() => Build(false);

    public static IReadOnlyDictionary<string, string?> Probe() => Build(true);

    public static bool IsInheritedClaudeVariable(string name) =>
        name.StartsWith("CLAUDE", StringComparison.Ordinal) || name.Contains("CLAUDE_CODE", StringComparison.Ordinal);

    private static Dictionary<string, string?> Build(bool probe)
    {
        var environment = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string name && IsInheritedClaudeVariable(name))
            {
                environment[name] = null;
            }
        }

        if (probe)
        {
            environment["DISABLE_AUTOUPDATER"] = "1";
        }

        return environment;
    }
}
