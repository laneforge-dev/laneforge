namespace Laneforge.Git.Parsing;

internal sealed record StatusParseResult(
    string? Branch,
    string? Head,
    GitUpstream? Upstream,
    IReadOnlyList<GitFileChange> Files,
    IReadOnlyList<string> Conflicted,
    IReadOnlyList<string> Untracked,
    IReadOnlyList<string> UntrackedDirectories);
