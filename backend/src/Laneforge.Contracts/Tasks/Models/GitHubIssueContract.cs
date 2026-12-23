namespace Laneforge.Contracts.Tasks.Models;

public sealed record GitHubIssueContract(int Number, string NodeId, string Title, string Url, IReadOnlyList<string> Labels, bool Imported);
