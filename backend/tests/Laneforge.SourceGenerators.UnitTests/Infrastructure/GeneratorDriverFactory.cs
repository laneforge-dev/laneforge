namespace Laneforge.SourceGenerators.UnitTests.Infrastructure;

internal static class GeneratorDriverFactory
{
    internal static GeneratorDriver Create(IIncrementalGenerator generator, string? rootNamespace = null) =>
        CSharpGeneratorDriver.Create(
            [generator.AsSourceGenerator()],
            parseOptions: new CSharpParseOptions(LanguageVersion.Latest),
            optionsProvider: CompilationFactory.Options(rootNamespace),
            driverOptions: new GeneratorDriverOptions(
                IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));
}
