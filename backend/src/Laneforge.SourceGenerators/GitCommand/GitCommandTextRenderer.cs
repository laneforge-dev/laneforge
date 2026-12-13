using Laneforge.SourceGenerators.GitCommand.Models;

namespace Laneforge.SourceGenerators.GitCommand;

internal static class GitCommandTextRenderer
{
    internal static SourceText Render(CommandSetModel model)
    {
        var writer = new SourceWriter().Header()
            .Line("using System;")
            .Line();
        if (model.Namespace.Length > 0)
        {
            writer.Line($"namespace {model.Namespace};").Line();
        }

        writer.Line(GeneratedHeader.Attribute)
            .Open($"{model.Accessibility} static class {model.EnumName}Text")
            .Line($"public static string ToText(this {model.EnumName} value) => value switch")
            .Line("{");
        foreach (var member in model.Members)
        {
            writer.Line($"    {model.EnumName}.{member.Name} => \"{member.Text}\",");
        }

        writer.Line("    _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)")
            .Line("};")
            .Line()
            .Line($"public static {model.EnumName} Parse(string text) =>")
            .Line($"    TryParse(text, out var value) ? value : throw new FormatException($\"Unknown {model.EnumName} text '{{text}}'.\");")
            .Line()
            .Open($"public static bool TryParse(string? text, out {model.EnumName} value)")
            .Open("switch (text)");
        foreach (var member in model.Members)
        {
            writer.Line($"case \"{member.Text}\": value = {model.EnumName}.{member.Name}; return true;");
        }

        writer.Line("default: value = default; return false;")
            .Close()
            .Close()
            .Close();
        return writer.ToSourceText();
    }
}
