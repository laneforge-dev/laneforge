using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

internal static class StoreMappingRenderer
{
    internal static SourceText Render(EquatableArray<StoreTableModel> tables)
    {
        var values = tables.SelectMany(static table => table.Columns)
            .Where(static column => column.Value is { Kind: not StoreValueKind.Plain })
            .Select(static column => column.Value!.Value)
            .GroupBy(static value => value.FullyQualifiedType, StringComparer.Ordinal)
            .Select(static group => group.First())
            .OrderBy(static value => value.FullyQualifiedType, StringComparer.Ordinal)
            .ToArray();
        var writer = new SourceWriter().Header()
            .Line("namespace Laneforge.Persistence;")
            .Line()
            .Line(GeneratedHeader.Attribute)
            .Open("internal static class StoreMapping")
            .Open("public static void Configure(global::SQLite.Framework.SQLiteModelBuilder builder)");
        foreach (var table in tables.OrderBy(static table => table.Table, StringComparer.Ordinal))
        {
            writer.Line($"builder.Entity<{table.FullyQualifiedEntity}>()")
                .Line($"    .ToTable(\"{Escape(table.Table)}\")");
            var keys = table.Columns.Where(static column => column.IsKey)
                .OrderBy(static column => column.KeyOrder)
                .ToArray();
            if (keys.Length == 1)
            {
                writer.Line($"    .HasKey(entity => entity.{keys[0].Property})");
                if (keys[0].IsRowId)
                {
                    writer.Line($"    .AutoIncrement(entity => entity.{keys[0].Property})");
                }
            }
            else
            {
                writer.Line($"    .HasKey(entity => new {{ {string.Join(", ", keys.Select(static key => "entity." + key.Property))} }})");
            }

            var columns = table.Columns.ToArray();
            for (var index = 0; index < columns.Length; index++)
            {
                var suffix = index == columns.Length - 1 ? ";" : string.Empty;
                writer.Line($"    .HasColumnName(entity => entity.{columns[index].Property}, \"{Escape(columns[index].Column)}\"){suffix}");
            }

            writer.Line();
        }

        writer.Close()
            .Line();
        var converters = values
            .Select(static value => (value.FullyQualifiedType, value.ConverterName))
            .ToList();
        if (StoreConverterRenderer.HasTimestamps(tables))
        {
            converters.Insert(0, (StoreConverterRenderer.TimestampType, StoreConverterRenderer.TimestampConverter));
        }

        if (converters.Count == 0)
        {
            writer.Line("public static global::SQLite.Framework.SQLiteOptionsBuilder AddConverters(this global::SQLite.Framework.SQLiteOptionsBuilder builder) => builder;");
        }
        else
        {
            writer.Line("public static global::SQLite.Framework.SQLiteOptionsBuilder AddConverters(this global::SQLite.Framework.SQLiteOptionsBuilder builder) =>")
                .Line("    builder");
            for (var index = 0; index < converters.Count; index++)
            {
                var suffix = index == converters.Count - 1 ? ";" : string.Empty;
                writer.Line($"        .AddTypeConverter<{converters[index].FullyQualifiedType}>(new {converters[index].ConverterName}()){suffix}");
            }
        }

        writer.Close();
        return writer.ToSourceText();
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
