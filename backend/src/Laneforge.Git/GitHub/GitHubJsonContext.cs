using System.Text.Json.Serialization;

namespace Laneforge.Git.GitHub;

[JsonSerializable(typeof(GhPullRequestJson))]
[JsonSerializable(typeof(IReadOnlyList<GhPullRequestJson>))]
[JsonSerializable(typeof(GhIssueJson))]
[JsonSerializable(typeof(IReadOnlyList<GhIssueJson>))]
internal sealed partial class GitHubJsonContext : JsonSerializerContext;
