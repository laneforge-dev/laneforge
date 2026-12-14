namespace Laneforge.Git.Parsing;

internal readonly record struct GitRef(string Name, string Commit, DateTimeOffset? CommittedAt);
