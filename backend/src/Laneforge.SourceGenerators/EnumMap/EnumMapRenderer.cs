using Laneforge.SourceGenerators.EnumMap.Models;

namespace Laneforge.SourceGenerators.EnumMap;

internal static class EnumMapRenderer
{
    internal static SourceText Render(EnumMapSet set)
    {
        var writer = new SourceWriter().Header();
        if (set.Namespace.Length > 0)
        {
            writer.Line($"namespace {set.Namespace};").Line();
        }

        writer.Open($"static partial class {set.ClassName}");
        var first = true;
        foreach (var map in set.Maps)
        {
            if (!first)
            {
                writer.Line();
            }

            first = false;
            writer.Line(GeneratedHeader.Attribute)
                .Line($"public static {map.Target} Map({map.Source} value) => value switch")
                .Line("{");
            foreach (var member in map.Members)
            {
                writer.Line($"    {map.Source}.{member} => {map.Target}.{member},");
            }

            writer.Line(map.Fallback is { } fallback
                    ? $"    _ => {map.Target}.{fallback}"
                    : "    _ => throw new global::System.ArgumentOutOfRangeException(nameof(value), value, null)")
                .Line("};");
        }

        return writer.Close().ToSourceText();
    }
}
