namespace Laneforge.SourceGenerators.UnitTests.Tests.Infrastructure;

internal sealed record GeneratorTestResult(
    string GeneratedSource,
    IReadOnlyList<Diagnostic> GeneratorDiagnostics,
    IReadOnlyList<Diagnostic> CompilationDiagnostics,
    Compilation OutputCompilation);
