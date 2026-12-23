using Laneforge.SourceGenerators.StoreMapping;

namespace Laneforge.SourceGenerators.UnitTests.StoreMapping;

public sealed class StoreMappingDiagnosticTests
{
    public static TheoryData<string, string> Cases => new()
    {
        { "LFSM001", "[StoreTable(\"rows\")] class Row { public int Id { get; set; } public decimal Amount { get; set; } }" },
        { "LFSM002", "enum State { Ready } [StoreTable(\"rows\")] class Row { public int Id { get; set; } public State State { get; set; } }" },
        { "LFSM003", "[StoreTable(\"rows\")] class Row { public string Name { get; set; } = \"\"; }" },
        { "LFSM004", "[StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreIndex(With = [\"Missing\"])] public int Rank { get; set; } }" },
        { "LFSM005", "class Parent { public int Id { get; set; } } [StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreForeignKey(typeof(Parent)), StoreIndex] public int ParentId { get; set; } }" },
        { "LFSM006", "[StoreTable(\"rows\")] class First { public int Id { get; set; } } [StoreTable(\"rows\")] class Second { public int Id { get; set; } }" },
        { "LFSM007", "[StoreTable(\"rows\")] class Row(int id) { public int Id { get; set; } = id; }" },
        { "LFSM008", "[StoreTable(\"parents\")] class Parent { public int Id { get; set; } } [StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreForeignKey(typeof(Parent))] public static int ParentId { get; set; } }" },
        { "LFSM009", "[StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreIndex, StoreIndex(With = [nameof(Rank)])] public int Kind { get; set; } public int Rank { get; set; } }" },
        { "LFSM009", "[StoreTable(\"rows\")] class Row { [StoreIndex] public int Id { get; set; } }" },
        { "LFSM009", "[StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreIndex(Filter = \"{Rank} > 0\"), StoreIndex(With = [nameof(Rank)])] public int Kind { get; set; } public int Rank { get; set; } }" },
        { "LFSM010", "[StoreTable(\"parents\")] class Parent { public System.Guid Id { get; set; } } [StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreForeignKey(typeof(Parent)), StoreIndex] public int ParentId { get; set; } }" },
        { "LFSM011", "[StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreIndex(Filter = \"{Missing} IS NULL\")] public int Rank { get; set; } }" },
        { "LFSM011", "[StoreTable(\"rows\"), StoreCheck(\"ck_rows_rank\", \"{Rank} > {State.Ready}\")] class Row { public int Id { get; set; } public int Rank { get; set; } }" },
        { "LFSM012", "[StoreTable(\"first\")] class First { public int Id { get; set; } [StoreIndex(Name = \"ix_same\")] public int Rank { get; set; } } [StoreTable(\"second\")] class Second { public int Id { get; set; } [StoreIndex(Name = \"ix_same\")] public int Rank { get; set; } }" },
        { "LFSM013", "[StoreTable(\"rows\")] class Row { [StoreKey(Order = 0)] public int A { get; set; } [StoreKey(Order = 0)] public int B { get; set; } }" },
        { "LFSM013", "[StoreTable(\"rows\")] class Row { [StoreKey(Order = 0)] public int A { get; set; } [StoreKey(Order = 2)] public int B { get; set; } }" },
        { "LFSM014", "[StoreTable(\"parents\")] class Parent { public int Id { get; set; } } [StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreForeignKey(typeof(Parent))] public int ParentId { get; set; } }" },
        { "LFSM014", "[StoreTable(\"parents\")] class Parent { public int Id { get; set; } } [StoreTable(\"rows\")] class Row { public int Id { get; set; } [StoreForeignKey(typeof(Parent)), StoreIndex(Filter = \"{ParentId} > 0\")] public int ParentId { get; set; } }" }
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
            [StoreTable("rows")] class Row { public int Id { get; set; } }
            """);

        run.GeneratedHintNames.Should().NotContain("Laneforge.Persistence.StoreMapping.g.cs");
    }

    [Fact]
    public void ReportsDiagnosticsAtThePropertyThatDeclaresThem()
    {
        var run = GeneratorRun.Execute(
            new StoreMappingGenerator(),
            """
            using Laneforge.Generators;
            [StoreTable("rows")]
            class Row
            {
                public int Id { get; set; }
                [StoreIndex(Filter = "{Missing} IS NULL")]
                public int Rank { get; set; }
            }
            """,
            references: [CompilationFactory.Reference<SQLite.Framework.SQLiteModelBuilder>()]);

        var diagnostic = run.GeneratorDiagnostics.Should().ContainSingle(diagnostic => diagnostic.Id == "LFSM011").Which;
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.Should().Be(6);
    }

    [Fact]
    public void ClassLevelIndexesAndForeignKeysDoNotCompile()
    {
        var run = GeneratorRun.Execute(
            new StoreMappingGenerator(),
            """
            using Laneforge.Generators;
            [StoreTable("rows"), StoreIndex]
            class Row { public int Id { get; set; } }
            """,
            references: [CompilationFactory.Reference<SQLite.Framework.SQLiteModelBuilder>()]);

        run.OutputCompilation.GetDiagnostics(TestContext.Current.CancellationToken).Should().Contain(diagnostic => diagnostic.Id == "CS0592");
    }

    [Fact]
    public void AcceptsAnIndexThatIsUniqueOnAPrefixOfAnotherIndex()
    {
        var run = GeneratorRun.Execute(
            new StoreMappingGenerator(),
            """
            using Laneforge.Generators;
            [StoreTable("rows")]
            class Row
            {
                public int Id { get; set; }
                [StoreIndex(IsUnique = true), StoreIndex(With = [nameof(Rank)])]
                public int Kind { get; set; }
                public int Rank { get; set; }
            }
            """,
            references: [CompilationFactory.Reference<SQLite.Framework.SQLiteModelBuilder>()]);

        run.GeneratorDiagnostics.Should().BeEmpty();
    }
}
