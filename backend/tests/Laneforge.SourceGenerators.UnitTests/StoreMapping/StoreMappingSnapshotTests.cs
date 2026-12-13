using Laneforge.SourceGenerators.StoreMapping;
using VerifyXunit;

namespace Laneforge.SourceGenerators.UnitTests.StoreMapping;

public sealed class StoreMappingSnapshotTests
{
    [Fact]
    public Task EmitsCompleteStoreMapping()
    {
        const string source = """
                              using System;
                              using Laneforge.Generators;

                              namespace Laneforge.Generators
                              {
                                  [AttributeUsage(AttributeTargets.Enum)]
                                  internal sealed class EnumTextAttribute : Attribute { }
                                  [AttributeUsage(AttributeTargets.Struct)]
                                  internal sealed class TextValueAttribute : Attribute { }
                              }

                              namespace App
                              {
                                  [EnumText]
                                  public enum State { Ready }
                                  public static class StateText
                                  {
                                      public static string ToText(this State value) => "ready";
                                      public static State Parse(string text) => State.Ready;
                                  }

                                  [TextValue]
                                  public readonly record struct AgentId(string Value);

                                  [StoreTable("parents")]
                                  public sealed class Parent
                                  {
                                      [StoreKey]
                                      public Guid Id { get; set; }
                                  }

                                  [StoreTable("widgets")]
                                  [StoreForeignKey(nameof(ParentId), typeof(Parent), OnDelete = StoreDelete.Cascade)]
                                  [StoreIndex(nameof(Name), IsUnique = true, Filter = "name <> ''")]
                                  public sealed class Widget
                                  {
                                      [StoreKey(AutoIncrement = true)]
                                      public long Id { get; set; }
                                      public Guid ParentId { get; set; }
                                      public string Name { get; set; } = "";
                                      public State State { get; set; }
                                      public AgentId AgentId { get; set; }
                                  }
                              }
                              """;

        var run = GeneratorRun.Execute(
            new StoreMappingGenerator(),
            source,
            references: [CompilationFactory.Reference<SQLite.Framework.SQLiteModelBuilder>()]);
        run.ShouldCompile();
        return Verifier.Verify(run.Driver);
    }
}
