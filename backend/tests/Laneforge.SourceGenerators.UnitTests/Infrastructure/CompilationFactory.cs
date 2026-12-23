using Microsoft.CodeAnalysis.Diagnostics;

namespace Laneforge.SourceGenerators.UnitTests.Infrastructure;

internal static class CompilationFactory
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    private static readonly ImmutableArray<MetadataReference> PlatformReferences =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(static path => !Path.GetFileName(path).StartsWith("SQLite.Framework", StringComparison.Ordinal))
        .Select(static path => MetadataReference.CreateFromFile(path))
    ];

    internal static CSharpCompilation Create(
        string source,
        string assemblyName = "GeneratorTests",
        IEnumerable<MetadataReference>? references = null) =>
        CSharpCompilation.Create(
            assemblyName,
            [Parse(source)],
            references is null ? PlatformReferences : PlatformReferences.AddRange(references),
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

    internal static SyntaxTree Parse(string source, string path = "TestSource.cs") =>
        CSharpSyntaxTree.ParseText(source, ParseOptions, path);

    internal static MetadataReference Reference<T>() =>
        MetadataReference.CreateFromFile(typeof(T).Assembly.Location);

    internal static MetadataReference EmitReference(CSharpCompilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        result.Diagnostics.Should().NotContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    internal static AnalyzerConfigOptionsProvider Options(string? rootNamespace = null) =>
        new TestAnalyzerConfigOptionsProvider(rootNamespace);

    private sealed class TestAnalyzerConfigOptionsProvider(string? rootNamespace) : AnalyzerConfigOptionsProvider
    {
        private readonly AnalyzerConfigOptions globalOptions = new TestAnalyzerConfigOptions(rootNamespace);

        public override AnalyzerConfigOptions GlobalOptions => globalOptions;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => TestAnalyzerConfigOptions.Empty;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => TestAnalyzerConfigOptions.Empty;
    }

    private sealed class TestAnalyzerConfigOptions(string? rootNamespace) : AnalyzerConfigOptions
    {
        internal static TestAnalyzerConfigOptions Empty { get; } = new(null);

        public override bool TryGetValue(string key, out string value)
        {
            if (key == "build_property.RootNamespace" && rootNamespace is { Length: > 0 })
            {
                value = rootNamespace;
                return true;
            }

            value = string.Empty;
            return false;
        }
    }
}
