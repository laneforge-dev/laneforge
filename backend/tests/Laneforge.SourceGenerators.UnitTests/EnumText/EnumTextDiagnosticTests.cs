using Laneforge.SourceGenerators.EnumText;

namespace Laneforge.SourceGenerators.UnitTests.EnumText;

public sealed class EnumTextDiagnosticTests
{
    public static TheoryData<string, string> Cases => new()
    {
        { "LFET001", "[EnumText] enum Value { Missing }" },
        { "LFET002", "[EnumText] enum Value { [Text(\"\")] Empty }" },
        { "LFET003", "[EnumText] enum Value { [Text(\"same\")] First, [Text(\"same\")] Second }" },
        { "LFET004", "enum Value { [Text(\"orphan\")] Orphan }" },
        { "LFET005", "[EnumText] enum Value { [Text(\"Not-Kebab\")] Invalid }" }
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReportsExpectedDiagnostic(string diagnosticId, string declaration)
    {
        var run = GeneratorRun.Execute(
            new EnumTextGenerator(),
            $$"""
              using Laneforge.Generators;
              {{declaration}}
              """);

        run.ShouldHaveDiagnostic(diagnosticId);
        run.GeneratorDiagnostics.Single(diagnostic => diagnostic.Id == diagnosticId)
            .Location.GetLineSpan().Path.Should().EndWith("TestSource.cs");
    }
}
