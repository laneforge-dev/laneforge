using Laneforge.SourceGenerators.StoreMapping;

namespace Laneforge.SourceGenerators.UnitTests.StoreMapping;

public sealed class StoreMappingCrossAssemblyTests
{
    [Fact]
    public void AcceptsEnumTextFromReferencedAssembly()
    {
        var contracts = CompilationFactory.Create(
            """
            using System;
            namespace Laneforge.Generators
            {
                [AttributeUsage(AttributeTargets.Enum)]
                public sealed class EnumTextAttribute : Attribute { }
            }
            namespace Contracts
            {
                [Laneforge.Generators.EnumText]
                public enum State { Ready }
                public static class StateText
                {
                    public static string ToText(this State value) => "ready";
                    public static State Parse(string text) => State.Ready;
                }
            }
            """,
            "Contracts");

        var run = GeneratorRun.Execute(
            new StoreMappingGenerator(),
            """
            using Contracts;
            using Laneforge.Generators;
            [StoreTable("rows")]
            public sealed class Row
            {
                [StoreKey] public int Id { get; set; }
                public State State { get; set; }
            }
            """,
            references:
            [
                CompilationFactory.EmitReference(contracts),
                CompilationFactory.Reference<SQLite.Framework.SQLiteModelBuilder>()
            ]);

        run.ShouldCompile();
        run.Source("Laneforge.Persistence.StateStoreConverter.g.cs")
            .Should().Contain("global::Contracts.StateText.Parse");
    }
}
