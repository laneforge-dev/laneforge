namespace Laneforge.SourceGenerators.EnumMap;

[Generator(LanguageNames.CSharp)]
public sealed class EnumMapGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static output =>
        {
            output.AddEmbeddedAttributeDefinition();
            EmbeddedSourceEmitter.Emit(output, EnumMapAttributesSource.Text);
        });

        var sets = context.SyntaxProvider.ForAttributeWithMetadataName(
                AttributeNames.EnumMap,
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntax, token) => EnumMapModelFactory.Create(syntax, token))
            .WithTrackingName(TrackingNames.EnumMapSets);

        context.RegisterSourceOutput(sets, static (output, set) =>
        {
            DiagnosticReporter.Report(output, set.Diagnostics);
            output.AddSource($"{set.HintPrefix}.EnumMap.g.cs", EnumMapRenderer.Render(set));
        });
    }
}
