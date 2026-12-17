namespace Laneforge.SourceGenerators.UnitTests.Infrastructure;

internal sealed record GeneratorRun(
    GeneratorDriver Driver,
    GeneratorDriverRunResult Result,
    CSharpCompilation OutputCompilation)
{
    internal ImmutableArray<Diagnostic> GeneratorDiagnostics => Result.Diagnostics;

    internal static GeneratorRun Execute(
        IIncrementalGenerator generator,
        string source,
        string assemblyName = "GeneratorTests",
        string? rootNamespace = null,
        IEnumerable<MetadataReference>? references = null)
    {
        var compilation = CompilationFactory.Create(source, assemblyName, references);
        return Execute(GeneratorDriverFactory.Create(generator, rootNamespace), compilation);
    }

    internal static GeneratorRun Execute(GeneratorDriver driver, CSharpCompilation compilation)
    {
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        return new GeneratorRun(driver, driver.GetRunResult(), (CSharpCompilation)output);
    }

    internal string Source(string hintName) =>
        Result.Results.Single().GeneratedSources.Single(source => source.HintName == hintName).SourceText.ToString();

    internal ImmutableArray<string> GeneratedHintNames =>
        [.. Result.Results.Single().GeneratedSources.Select(static source => source.HintName)];

    internal void ShouldCompile()
    {
        GeneratorDiagnostics.Should().NotContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        OutputCompilation.GetDiagnostics().Should()
            .NotContain(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning);
    }

    internal void ShouldHaveDiagnostic(string id)
    {
        GeneratorDiagnostics.Should().ContainSingle(diagnostic => diagnostic.Id == id);
        GeneratorDiagnostics.Should().NotContain(static diagnostic => diagnostic.Id == "CS8785");
    }

    internal object? Invoke(string typeName, string methodName)
    {
        using var stream = new MemoryStream();
        var emit = OutputCompilation.Emit(stream);
        emit.Diagnostics.Should().NotContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        stream.Position = 0;
        var assembly = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromStream(stream);
        return assembly.GetType(typeName, throwOnError: true)!
            .GetMethod(methodName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!
            .Invoke(null, null);
    }
}
