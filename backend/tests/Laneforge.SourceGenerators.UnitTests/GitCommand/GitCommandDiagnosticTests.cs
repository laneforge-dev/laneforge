using Laneforge.SourceGenerators.GitCommand;

namespace Laneforge.SourceGenerators.UnitTests.GitCommand;

public sealed class GitCommandDiagnosticTests
{
    public static TheoryData<string, string> Cases => new()
    {
        { "LFGC001", "public sealed record Entry(Command Command); [GitCommands(typeof(Entry))] enum Command { Missing }" },
        { "LFGC002", "public sealed record Entry(Command Command); [GitCommands(typeof(Entry))] enum Command { [GitCommand(\" \", GitUndo.NotNeeded)] Empty }" },
        { "LFGC003", "[GhCommands] enum Command { [GhCommand(\"pr view\", GitUndo.Supported)] Invalid }" },
        { "LFGC004", "public sealed record Entry(Command Command); [GitCommands(typeof(Entry))] enum Command { [GitCommand(\"status\", GitUndo.NotNeeded, GitFinalize.Required)] Invalid }" },
        { "LFGC005", "public sealed record Entry(string Command); [GitCommands(typeof(Entry))] enum Command { [GitCommand(\"status\", GitUndo.NotNeeded)] Status }" },
        { "LFGC006", "public sealed record Entry(Command Command); [GitCommands(typeof(Entry))] enum Command { [GitCommand(\"worktree add\", GitUndo.NotNeeded)] Worktree_Add }" }
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReportsExpectedDiagnostic(string diagnosticId, string declarations)
    {
        var run = GeneratorRun.Execute(
            new GitCommandGenerator(),
            $$"""
              using Laneforge.Generators;
              {{declarations}}
              """);

        run.ShouldHaveDiagnostic(diagnosticId);
        run.GeneratorDiagnostics.Single(diagnostic => diagnostic.Id == diagnosticId)
            .Location.GetLineSpan().Path.Should().EndWith("TestSource.cs");
    }
}
