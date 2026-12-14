using Laneforge.Git.Models.Commands;

namespace Laneforge.Testing.Git;

public sealed record FakeGitCall(string Path, GitCommand Command, bool InTransaction);
