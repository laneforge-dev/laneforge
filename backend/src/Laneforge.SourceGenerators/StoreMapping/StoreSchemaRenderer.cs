using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

internal static class StoreSchemaRenderer
{
    internal static void Emit(SourceProductionContext output, EquatableArray<StoreTableModel> tables)
    {
        foreach (var table in tables)
        {
            var accessibility = table.IsPublic ? "public" : "internal";
            var writer = new SourceWriter().Header();
            if (table.Namespace.Length > 0)
            {
                writer.Line($"namespace {table.Namespace};")
                    .Line();
            }

            writer.Line(GeneratedHeader.Attribute)
                .Open($"{accessibility} static class {table.Name}Table")
                .Line($"public const string Name = \"{Escape(table.Table)}\";")
                .Close()
                .Line()
                .Line(GeneratedHeader.Attribute)
                .Open($"{accessibility} static class {table.Name}Columns");
            foreach (var column in table.Columns)
            {
                writer.Line($"public const string {column.Property} = \"{Escape(column.Column)}\";");
            }

            writer.Close();
            var prefix = table.Namespace.Length > 0 ? table.Namespace + "." : string.Empty;
            output.AddSource($"{prefix}{table.Name}Schema.g.cs", writer.ToSourceText());
        }
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
