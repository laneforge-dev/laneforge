namespace Laneforge.Git.Models.GitHub;

public sealed record GitHubIssue(string NodeId, int Number, string Title, string Body, string Url, IReadOnlyList<string> Labels);
