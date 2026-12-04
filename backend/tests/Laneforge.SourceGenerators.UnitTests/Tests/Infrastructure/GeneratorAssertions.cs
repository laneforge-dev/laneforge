namespace Laneforge.SourceGenerators.UnitTests.Tests.Infrastructure;

internal static class GeneratorAssertions
{
    internal static void AssertNoErrors(GeneratorTestResult result)
    {
        result.GeneratorDiagnostics.Should()
            .NotContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        result.CompilationDiagnostics.Should()
            .NotContain(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning);
    }

    internal static void AssertError(GeneratorTestResult result, string diagnosticId)
    {
        result.GeneratorDiagnostics.Should()
            .ContainSingle(diagnostic => diagnostic.Id == diagnosticId)
            .Which.Severity.Should().Be(DiagnosticSeverity.Error);
        result.GeneratorDiagnostics.Should().NotContain(static diagnostic => diagnostic.Id == "CS8785");
    }

    internal static void AssertErrorAndOmitted(string source, string diagnosticId, string omittedText)
    {
        var result = GeneratorTestHelper.Run(source);

        AssertError(result, diagnosticId);
        result.GeneratedSource.Should().NotContain(omittedText);
    }

    internal static int Count(string value, string search)
    {
        var count = 0;
        var index = 0;

        while ((index = value.IndexOf(search, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += search.Length;
        }

        return count;
    }
}
