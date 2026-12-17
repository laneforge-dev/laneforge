using Laneforge.SourceGenerators.GitCommand;
using VerifyXunit;

namespace Laneforge.SourceGenerators.UnitTests.GitCommand;

public sealed class GitCommandSnapshotTests
{
    [Fact]
    public Task EmitsGitAndGhCommandSets()
    {
        const string source = """
                              using Laneforge.Generators;

                              namespace App;

                              public sealed record Entry(Command Command);

                              [GitCommands(typeof(Entry))]
                              public enum Command
                              {
                                  [GitCommand("worktree add", GitUndo.Supported, GitFinalize.Required)]
                                  WorktreeAdd,
                                  [GitCommand("status", GitUndo.NotNeeded)]
                                  Status,
                                  [GitCommand("reset", GitUndo.NotPossible)]
                                  Reset
                              }

                              [GhCommands]
                              public enum GhCommand
                              {
                                  [GhCommand("pr view", GitUndo.NotNeeded)]
                                  PullRequestView
                              }
                              """;

        var run = GeneratorRun.Execute(new GitCommandGenerator(), source);
        run.ShouldCompile();
        return Verifier.Verify(run.Driver);
    }
}
