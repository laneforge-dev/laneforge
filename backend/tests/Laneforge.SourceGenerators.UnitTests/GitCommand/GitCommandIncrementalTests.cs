using Laneforge.SourceGenerators.GitCommand;

namespace Laneforge.SourceGenerators.UnitTests.GitCommand;

public sealed class GitCommandIncrementalTests
{
    [Fact]
    public void UnrelatedEditIsCached() =>
        IncrementalAssertions.AssertUnrelatedEditIsCached(
            new GitCommandGenerator(),
            """
            using Laneforge.Generators;
            public sealed record Entry(Command Command);
            [GitCommands(typeof(Entry))]
            enum Command { [GitCommand("status", GitUndo.NotNeeded)] Status }
            [GhCommands]
            enum GhCommand { [GhCommand("pr view", GitUndo.NotNeeded)] PullRequestView }
            """,
            "GitCommandSets",
            "GhCommandSets");
}
