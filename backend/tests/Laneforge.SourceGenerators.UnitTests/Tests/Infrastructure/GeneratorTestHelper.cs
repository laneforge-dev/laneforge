namespace Laneforge.SourceGenerators.UnitTests.Tests.Infrastructure;

internal static class GeneratorTestHelper
{
    internal const string DefaultAssemblyName = "GeneratorTests";

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    private static readonly MetadataReference[] References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(static path => MetadataReference.CreateFromFile(path))
    ];

    internal static GeneratorTestResult Run(string source, string assemblyName = DefaultAssemblyName)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, ParseOptions, "TestSource.cs");
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [syntaxTree],
            References,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new ServiceCollectionGenerator().AsSourceGenerator()],
            parseOptions: ParseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out var outputCompilation,
            out _);

        var runResult = driver.GetRunResult();
        var generatedSource = runResult.Results
            .Single()
            .GeneratedSources
            .Single(static generated => generated.HintName == ServiceCollectionGenerator.HintName)
            .SourceText
            .ToString();

        return new GeneratorTestResult(
            generatedSource,
            runResult.Diagnostics,
            outputCompilation.GetDiagnostics(),
            outputCompilation);
    }
}
