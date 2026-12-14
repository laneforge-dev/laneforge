namespace Laneforge.Git.Process;

[SingletonService]
internal sealed class GitEnvironment(IOptions<GitOptions> options)
{
    private static readonly KeyValuePair<string, string?>[] Fixed =
    [
        new("GIT_OPTIONAL_LOCKS", "0"),
        new("GIT_TERMINAL_PROMPT", "0"),
        new("LC_ALL", "C"),
        new("GIT_EDITOR", "true"),
        new("GIT_SEQUENCE_EDITOR", "true"),
        new("GIT_MERGE_AUTOEDIT", "no"),
        new("GIT_LITERAL_PATHSPECS", "1"),
        new("GIT_DIR", null),
        new("GIT_WORK_TREE", null),
        new("GIT_INDEX_FILE", null),
        new("GIT_COMMON_DIR", null),
        new("GIT_OBJECT_DIRECTORY", null),
        new("GIT_NAMESPACE", null),
        new("GIT_PREFIX", null)
    ];

    private static readonly KeyValuePair<string, string?>[] GitHubFixed =
    [
        new("GH_PROMPT_DISABLED", "1"),
        new("GH_NO_UPDATE_NOTIFIER", "1"),
        new("NO_COLOR", "1")
    ];

    public FrozenDictionary<string, string?> Variables { get; } = Build(Fixed, [], options.Value.AdditionalEnvironment);

    public FrozenDictionary<string, string?> GitHubVariables { get; } = Build(Fixed, GitHubFixed, options.Value.AdditionalEnvironment);

    private static FrozenDictionary<string, string?> Build(
        KeyValuePair<string, string?>[] fixedVariables,
        KeyValuePair<string, string?>[] extraVariables,
        Dictionary<string, string> additional)
    {
        var variables = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var variable in fixedVariables)
        {
            variables[variable.Key] = variable.Value;
        }

        foreach (var variable in extraVariables)
        {
            variables[variable.Key] = variable.Value;
        }

        foreach (var variable in additional)
        {
            variables[variable.Key] = variable.Value;
        }

        return variables.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
