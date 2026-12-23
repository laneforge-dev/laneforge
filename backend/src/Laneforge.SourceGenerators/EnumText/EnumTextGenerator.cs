using Laneforge.SourceGenerators.EnumText.Models;

namespace Laneforge.SourceGenerators.EnumText;

[Generator(LanguageNames.CSharp)]
public sealed class EnumTextGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static output =>
        {
            output.AddEmbeddedAttributeDefinition();
            EmbeddedSourceEmitter.Emit(output, EnumTextAttributesSource.Text);
        });

        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
                AttributeNames.EnumText,
                static (node, _) => node is EnumDeclarationSyntax,
                static (syntax, token) => EnumTextModelFactory.Create(syntax, token))
            .WithTrackingName(TrackingNames.EnumTextModels);
        var orphanTexts = context.SyntaxProvider.ForAttributeWithMetadataName(
                AttributeNames.Text,
                static (node, _) => node is EnumMemberDeclarationSyntax,
                static (syntax, token) => EnumTextModelFactory.ValidateTextMember(syntax, token))
            .Where(static diagnostic => diagnostic is not null);

        context.RegisterSourceOutput(orphanTexts, static (output, diagnostic) =>
            output.ReportDiagnostic(diagnostic!.Value.ToDiagnostic()));
        context.RegisterSourceOutput(models, static (output, result) =>
        {
            DiagnosticReporter.Report(output, result.Diagnostics);
            if (result.Model is { } model)
            {
                output.AddSource($"{model.HintPrefix}.EnumText.g.cs", EnumTextRenderer.Render(model));
            }
        });
    }
}
