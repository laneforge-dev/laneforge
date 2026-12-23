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
                                  [AttributeUsage(AttributeTargets.Field)]
                                  internal sealed class TextAttribute : Attribute { public TextAttribute(string text) { } }
                              }

                              namespace App
                              {
                                  [EnumText]
                                  public enum State { [Text("ready")] Ready }
                                  public static class StateText
                                  {
                                      public static string ToText(this State value) => "ready";
                                      public static State Parse(string text) => State.Ready;
                                  }

                                  [TextValue]
                                  public readonly record struct AgentId(string Value);

                                  [StoreTable("parents")]
                                  [StoreCheck("ck_parents_rank", "{Rank} >= 0")]
                                  public sealed class Parent
                                  {
                                      public Guid Id { get; set; }
                                      public int Rank { get; set; }
                                  }

                                  [StoreTable("widgets")]
                                  public sealed class Widget
                                  {
                                      public long Id { get; set; }
                                      [StoreForeignKey(typeof(Parent), OnDelete = StoreDelete.Cascade)]
                                      [StoreIndex(With = [nameof(State)])]
                                      public Guid ParentId { get; set; }
                                      [StoreIndex(IsUnique = true, Filter = "{Name} <> '' AND {State} = {State.Ready}")]
                                      public string Name { get; set; } = "";
                                      public State State { get; set; }
                                      public AgentId AgentId { get; set; }
                                      public DateTimeOffset? SeenAt { get; set; }
                                  }

                                  [StoreTable("widget_tags")]
                                  public sealed class WidgetTag
                                  {
                                      [StoreKey(Order = 0)]
                                      [StoreForeignKey(typeof(Widget), OnDelete = StoreDelete.Cascade)]
                                      public long WidgetId { get; set; }
                                      [StoreKey(Order = 1)]
                                      public string Tag { get; set; } = "";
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
