using Laneforge.SourceGenerators.EnumMap;

namespace Laneforge.SourceGenerators.UnitTests.EnumMap;

public sealed class EnumMapTests
{
    private const string Enums = """
                                 using Laneforge.Generators;
                                 namespace App;
                                 enum Source { One, Two }
                                 enum Target { Two, One }
                                 enum Small { One }
                                 """;

    [Fact]
    public void Members_are_mapped_by_name()
    {
        var run = GeneratorRun.Execute(new EnumMapGenerator(), Enums + "[EnumMap<Source, Target>] static partial class Mapper;");

        run.GeneratorDiagnostics.Should().BeEmpty();
        run.Source("App.Mapper.EnumMap.g.cs").Should().Contain("global::App.Source.One => global::App.Target.One,")
            .And.Contain("global::App.Source.Two => global::App.Target.Two,")
            .And.Contain("ArgumentOutOfRangeException");
    }

    [Fact]
    public void A_member_without_a_target_is_an_error() =>
        GeneratorRun.Execute(new EnumMapGenerator(), Enums + "[EnumMap<Source, Small>] static partial class Mapper;")
            .ShouldHaveDiagnostic("LFEM001");

    [Fact]
    public void A_fallback_takes_members_without_a_target()
    {
        var run = GeneratorRun.Execute(new EnumMapGenerator(), Enums + "[EnumMap<Source, Small>(Small.One)] static partial class Mapper;");

        run.GeneratorDiagnostics.Should().BeEmpty();
        run.Source("App.Mapper.EnumMap.g.cs").Should().Contain("_ => global::App.Small.One").And.NotContain("Source.Two");
    }

    [Fact]
    public void Unrelated_edits_are_cached() =>
        IncrementalAssertions.AssertUnrelatedEditIsCached(
            new EnumMapGenerator(),
            Enums + "[EnumMap<Source, Target>] static partial class Mapper;",
            "EnumMapSets");
}
