using Laneforge.SourceGenerators.GitCommand.Models;

namespace Laneforge.SourceGenerators.GitCommand;

internal static class GitCommandInfoRenderer
{
    internal static SourceText Render(CommandSetModel model)
    {
        var writer = Start(model)
            .Open($"internal static class {model.EnumName}Info");
        WriteSwitch(writer, "string", "Words", model, static member => $"\"{member.Words}\"");
        WriteSwitch(writer, "GitUndo", "Undo", model, static member => $"GitUndo.{member.Undo}");
        if (model.Kind == CommandSetKind.Git)
        {
            WriteSwitch(writer, "GitFinalize", "Finalize", model, static member => $"GitFinalize.{member.Finalize}");
        }

        writer.Close();
        return writer.ToSourceText();
    }

    private static void WriteSwitch(
        SourceWriter writer,
        string returnType,
        string method,
        CommandSetModel model,
        Func<CommandMember, string> value)
    {
        writer.Line($"public static {returnType} {method}({model.EnumName} command) => command switch")
            .Line("{");
        foreach (var member in model.Members)
        {
            writer.Line($"    {model.EnumName}.{member.Name} => {value(member)},");
        }

        writer.Line("    _ => throw new ArgumentOutOfRangeException(nameof(command), command, null)")
            .Line("};")
            .Line();
    }

    private static SourceWriter Start(CommandSetModel model)
    {
        var writer = new SourceWriter().Header()
            .Line("using System;")
            .Line("using Laneforge.Generators;")
            .Line();
        if (model.Namespace.Length > 0)
        {
            writer.Line($"namespace {model.Namespace};").Line();
        }

        return writer.Line(GeneratedHeader.Attribute);
    }
}
