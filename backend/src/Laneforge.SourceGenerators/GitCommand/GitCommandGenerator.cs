using Laneforge.SourceGenerators.GitCommand.Models;

namespace Laneforge.SourceGenerators.GitCommand;

[Generator(LanguageNames.CSharp)]
public sealed class GitCommandGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static output =>
        {
            output.AddEmbeddedAttributeDefinition();
            EmbeddedSourceEmitter.Emit(output, GitCommandAttributesSource.Text);
        });

        var gitSets = Find(context, AttributeNames.GitCommands, CommandSetKind.Git)
            .WithTrackingName(TrackingNames.GitCommandSets);
        var ghSets = Find(context, AttributeNames.GhCommands, CommandSetKind.Gh)
            .WithTrackingName(TrackingNames.GhCommandSets);

        context.RegisterSourceOutput(gitSets, static (output, result) => Emit(output, result));
        context.RegisterSourceOutput(ghSets, static (output, result) => Emit(output, result));
    }

    private static IncrementalValuesProvider<CommandSetResult> Find(
        IncrementalGeneratorInitializationContext context,
        string attribute,
        CommandSetKind kind) =>
        context.SyntaxProvider.ForAttributeWithMetadataName(
            attribute,
            static (node, _) => node is EnumDeclarationSyntax,
            (syntax, token) => GitCommandModelFactory.Create(syntax, kind, token));

    private static void Emit(SourceProductionContext output, CommandSetResult result)
    {
        DiagnosticReporter.Report(output, result.Diagnostics);
        if (result.Model is not { } model)
        {
            return;
        }

        var kind = model.Kind == CommandSetKind.Git ? "GitCommand" : "GhCommand";
        output.AddSource($"{model.HintPrefix}.{kind}Info.g.cs", GitCommandInfoRenderer.Render(model));
        output.AddSource($"{model.HintPrefix}.{kind}Text.g.cs", GitCommandTextRenderer.Render(model));
        if (model.Kind == CommandSetKind.Git)
        {
            output.AddSource($"{model.HintPrefix}.GitUndoHandlers.g.cs", GitCommandHandlersRenderer.RenderUndo(model));
            output.AddSource($"{model.HintPrefix}.GitFinalizeHandlers.g.cs", GitCommandHandlersRenderer.RenderFinalize(model));
        }
    }
}
