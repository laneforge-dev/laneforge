using Laneforge.Common.Abstraction.Environment;

namespace Laneforge.Agents.Claude;

[SingletonService]
internal sealed class ClaudeProcessEnvironment(IUserEnvironment environment)
{
    public IReadOnlyDictionary<string, string?> Clean() => Build(false);

    public IReadOnlyDictionary<string, string?> Probe() => Build(true);

    public static bool IsInheritedClaudeVariable(string name) =>
        name.StartsWith("CLAUDE", StringComparison.Ordinal) || name.Contains("CLAUDE_CODE", StringComparison.Ordinal);

    private Dictionary<string, string?> Build(bool probe)
    {
        var variables = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var name in environment.Variables().Keys)
        {
            if (IsInheritedClaudeVariable(name))
            {
                variables[name] = null;
            }
        }

        if (probe)
        {
            variables["DISABLE_AUTOUPDATER"] = "1";
        }

        return variables;
    }
}
