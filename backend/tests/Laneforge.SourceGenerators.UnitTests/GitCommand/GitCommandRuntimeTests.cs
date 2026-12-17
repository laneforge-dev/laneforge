using Laneforge.SourceGenerators.GitCommand;

namespace Laneforge.SourceGenerators.UnitTests.GitCommand;

public sealed class GitCommandRuntimeTests
{
    [Fact]
    public void DispatchesSupportedHandlersAndRejectsNotPossible()
    {
        const string source = """
                              using System;
                              using System.Threading;
                              using System.Threading.Tasks;
                              using Laneforge.Generators;

                              public sealed record Entry(Command Command);

                              [GitCommands(typeof(Entry))]
                              public enum Command
                              {
                                  [GitCommand("worktree add", GitUndo.Supported, GitFinalize.Required)] WorktreeAdd,
                                  [GitCommand("reset", GitUndo.NotPossible)] Reset
                              }

                              internal sealed class Handlers : GitUndoHandlers
                              {
                                  internal static bool Called { get; private set; }
                                  protected override Task UndoWorktreeAddAsync(Entry entry, CancellationToken cancellationToken)
                                  {
                                      Called = true;
                                      return Task.CompletedTask;
                                  }
                              }

                              internal sealed class Finalizers : GitFinalizeHandlers
                              {
                                  internal static bool Called { get; private set; }
                                  protected override Task FinalizeWorktreeAddAsync(Entry entry, CancellationToken cancellationToken)
                                  {
                                      Called = true;
                                      return Task.CompletedTask;
                                  }
                              }

                              public static class Probe
                              {
                                  public static bool Run()
                                  {
                                      new Handlers().UndoAsync(new Entry(Command.WorktreeAdd), default).GetAwaiter().GetResult();
                                      new Finalizers().FinalizeAsync(new Entry(Command.WorktreeAdd), default).GetAwaiter().GetResult();
                                      try { new Handlers().UndoAsync(new Entry(Command.Reset), default).GetAwaiter().GetResult(); }
                                      catch (InvalidOperationException) { return Handlers.Called && Finalizers.Called; }
                                      return false;
                                  }
                              }
                              """;

        var run = GeneratorRun.Execute(new GitCommandGenerator(), source, assemblyName: $"GitCommandRuntime{Guid.NewGuid():N}");
        run.Invoke("Probe", "Run").Should().Be(true);
    }
}
