using System.Text.Json.Serialization;

namespace Laneforge.Git.GitHub;

[JsonSerializable(typeof(GhPullRequestJson))]
[JsonSerializable(typeof(IReadOnlyList<GhPullRequestJson>))]
internal sealed partial class GitHubJsonContext : JsonSerializerContext;
