using Laneforge.SourceGenerators.StoreMapping;

namespace Laneforge.SourceGenerators.UnitTests.StoreMapping;

public sealed class StoreMappingDiagnosticTests
{
    public static TheoryData<string, string> Cases => new()
    {
        { "LFSM001", "[StoreTable(\"rows\")] class Row { [StoreKey] public int Id { get; set; } public decimal Amount { get; set; } }" },
        { "LFSM002", "enum State { Ready } [StoreTable(\"rows\")] class Row { [StoreKey] public int Id { get; set; } public State State { get; set; } }" },
        { "LFSM003", "[StoreTable(\"rows\")] class Row { public string Name { get; set; } = \"\"; }" },
        { "LFSM004", "[StoreTable(\"rows\"), StoreIndex(\"Missing\")] class Row { [StoreKey] public int Id { get; set; } }" },
        { "LFSM005", "class Parent { public int Id { get; set; } } [StoreTable(\"rows\"), StoreForeignKey(nameof(ParentId), typeof(Parent))] class Row { [StoreKey] public int Id { get; set; } public int ParentId { get; set; } }" },
        { "LFSM006", "[StoreTable(\"rows\")] class First { [StoreKey] public int Id { get; set; } } [StoreTable(\"rows\")] class Second { [StoreKey] public int Id { get; set; } }" },
        { "LFSM007", "[StoreTable(\"rows\")] class Row(int id) { [StoreKey] public int Id { get; set; } = id; }" }
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReportsExpectedDiagnostic(string diagnosticId, string declarations)
    {
        var run = GeneratorRun.Execute(
            new StoreMappingGenerator(),
            $$"""
              using Laneforge.Generators;
              {{declarations}}
              """,
            references: [CompilationFactory.Reference<SQLite.Framework.SQLiteModelBuilder>()]);

        run.ShouldHaveDiagnostic(diagnosticId);
    }

    [Fact]
    public void EmitsNoMappingWithoutSqliteReference()
    {
        var run = GeneratorRun.Execute(
            new StoreMappingGenerator(),
            """
            using Laneforge.Generators;
            [StoreTable("rows")] class Row { [StoreKey] public int Id { get; set; } }
            """);

        run.GeneratedHintNames.Should().NotContain("Laneforge.Persistence.StoreMapping.g.cs");
    }
}
