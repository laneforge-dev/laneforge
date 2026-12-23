using Laneforge.SourceGenerators.EnumText.Models;

namespace Laneforge.SourceGenerators.EnumText;

internal static class EnumTextRenderer
{
    internal static SourceText Render(EnumTextModel model)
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
            .Line()
            .Open($"public static bool TryParse(ReadOnlySpan<byte> utf8, out {model.EnumName} value)");
        foreach (var member in model.Members)
        {
            writer.Open($"if (utf8.SequenceEqual(\"{member.Text}\"u8))")
                .Line($"value = {model.EnumName}.{member.Name};")
                .Line("return true;")
                .Close();
        }

        writer.Line("value = default;")
            .Line("return false;")
            .Close()
            .Line()
            .Line($"public static ReadOnlySpan<byte> ToUtf8(this {model.EnumName} value) => value switch")
            .Line("{");
        foreach (var member in model.Members)
        {
            writer.Line($"    {model.EnumName}.{member.Name} => \"{member.Text}\"u8,");
        }

        writer.Line("    _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)")
            .Line("};")
            .Close();
        return writer.ToSourceText();
    }
}
