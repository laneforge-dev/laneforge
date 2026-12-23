using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

[Generator(LanguageNames.CSharp)]
public sealed class StoreMappingGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static output =>
        {
            output.AddEmbeddedAttributeDefinition();
            EmbeddedSourceEmitter.Emit(output, StoreAttributesSource.Text);
        });

        var tables = context.SyntaxProvider.ForAttributeWithMetadataName(
                AttributeNames.StoreTable,
                static (node, _) => node is TypeDeclarationSyntax,
                static (syntax, token) => StoreTableModelFactory.Create(syntax, token))
            .WithTrackingName(TrackingNames.StoreTables);
        var sqlite = context.CompilationProvider
            .Select(static (compilation, _) =>
                compilation.GetTypeByMetadataName("SQLite.Framework.SQLiteModelBuilder") is not null)
            .WithTrackingName(TrackingNames.StoreAvailable);

        context.RegisterSourceOutput(tables, static (output, result) =>
            DiagnosticReporter.Report(output, result.Diagnostics));
        var input = tables.Where(static result => result.Model is not null)
            .Select(static (result, _) => result.Model!.Value)
            .Collect()
            .Combine(sqlite)
            .Select(static (pair, _) => new StoreMappingInput(
                new EquatableArray<StoreTableModel>(pair.Left),
                pair.Right))
            .WithTrackingName(TrackingNames.StoreInput);

        context.RegisterSourceOutput(input, static (output, source) =>
        {
            if (!source.SqliteAvailable || source.Tables.IsEmpty)
            {
                return;
            }

            StoreTableModelFactory.ReportCrossTableDiagnostics(output, source.Tables);
            output.AddSource("Laneforge.Persistence.StoreMapping.g.cs", StoreMappingRenderer.Render(source.Tables));
            output.AddSource("Laneforge.Persistence.StoreModel.g.cs", StoreModelRenderer.Render(source.Tables));
            StoreModelRenderer.EmitInfoRecords(output);
            StoreConverterRenderer.Emit(output, source.Tables);
            StoreSchemaRenderer.Emit(output, source.Tables);
        });
    }
}
