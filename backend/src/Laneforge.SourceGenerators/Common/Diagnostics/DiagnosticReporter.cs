namespace Laneforge.SourceGenerators.Common.Diagnostics;

internal static class DiagnosticReporter
{
    internal static void Report(
        SourceProductionContext output,
        EquatableArray<GeneratorDiagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
        {
            output.ReportDiagnostic(diagnostic.ToDiagnostic());
        }
    }
}
