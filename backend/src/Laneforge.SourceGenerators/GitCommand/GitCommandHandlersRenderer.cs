using Laneforge.SourceGenerators.GitCommand.Models;

namespace Laneforge.SourceGenerators.GitCommand;

internal static class GitCommandHandlersRenderer
{
    internal static SourceText RenderUndo(CommandSetModel model) =>
        Render(
            model,
            "GitUndoHandlers",
            "UndoAsync",
            "Undo",
            static member => member.Undo == CommandUndo.Supported);

    internal static SourceText RenderFinalize(CommandSetModel model) =>
        Render(
            model,
            "GitFinalizeHandlers",
            "FinalizeAsync",
            "Finalize",
            static member => member.Finalize == CommandFinalize.Required);

    private static SourceText Render(
        CommandSetModel model,
        string className,
        string dispatcher,
        string methodPrefix,
        Func<CommandMember, bool> include)
    {
        var entry = model.FullyQualifiedEntry ?? throw new InvalidOperationException("Git commands require an entry type.");
        var members = model.Members.Where(include).ToArray();
        var writer = new SourceWriter().Header()
            .Line("using System;")
            .Line("using System.Threading;")
            .Line("using System.Threading.Tasks;")
            .Line();
        if (model.Namespace.Length > 0)
        {
            writer.Line($"namespace {model.Namespace};").Line();
        }

        writer.Line(GeneratedHeader.Attribute)
            .Open($"internal abstract class {className}")
            .Line($"public Task {dispatcher}({entry} entry, CancellationToken cancellationToken) => entry.Command switch")
            .Line("{");
        foreach (var member in members)
        {
            writer.Line($"    {model.EnumName}.{member.Name} => {methodPrefix}{member.Name}Async(entry, cancellationToken),");
        }

        writer.Line($"    _ => throw new InvalidOperationException($\"Git command '{{entry.Command}}' has no {methodPrefix.ToLowerInvariant()}.\")")
            .Line("};")
            .Line();
        foreach (var member in members)
        {
            writer.Line($"protected abstract Task {methodPrefix}{member.Name}Async({entry} entry, CancellationToken cancellationToken);");
        }

        writer.Close();
        return writer.ToSourceText();
    }
}
