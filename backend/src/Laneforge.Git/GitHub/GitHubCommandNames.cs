namespace Laneforge.Git.GitHub;

internal static class GitHubCommandNames
{
    private static readonly FrozenDictionary<GhCommand, string> Names =
        Enum.GetValues<GhCommand>().ToFrozenDictionary(command => command, command => "gh-" + command.ToText());

    public static string Of(GhCommand command) => Names[command];
}
