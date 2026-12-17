using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

internal static class StoreModelRenderer
{
    internal static SourceText Render(EquatableArray<StoreTableModel> tables)
    {
        var writer = new SourceWriter().Header()
            .Line("using System;")
            .Line("using System.Collections.Generic;")
            .Line("using Laneforge.Generators;")
            .Line()
            .Line("namespace Laneforge.Persistence;")
            .Line()
            .Line(GeneratedHeader.Attribute)
            .Open("internal static class StoreModel")
            .Line("public static IReadOnlyList<StoreTableInfo> Tables { get; } =")
            .Line("[");
        foreach (var table in tables.OrderBy(static table => table.Table, StringComparer.Ordinal))
        {
            var keys = table.Columns.Where(static column => column.IsKey)
                .OrderBy(static column => column.KeyOrder)
                .Select(static column => $"\"{Escape(column.Property)}\"");
            writer.Line("    new StoreTableInfo(")
                .Line($"        typeof({table.FullyQualifiedEntity}),")
                .Line($"        \"{Escape(table.Table)}\",")
                .Line($"        [{string.Join(", ", keys)}],")
                .Line("        [");
            foreach (var column in table.Columns)
            {
                writer.Line($"            new StoreColumnInfo(\"{Escape(column.Property)}\", \"{Escape(column.Column)}\", {Bool(column.IsNullable)}, {Bool(column.IsAutoIncrement)}, {Literal(column.DefaultSql)}),");
            }

            writer.Line("        ],")
                .Line("        [");
            foreach (var index in table.Indexes)
            {
                writer.Line($"            new StoreIndexInfo(\"{Escape(index.Name)}\", [{string.Join(", ", index.Properties.Select(static property => $"\"{Escape(property)}\""))}], {Bool(index.IsUnique)}, {Literal(index.Filter)}),");
            }

            writer.Line("        ],")
                .Line("        [");
            foreach (var key in table.ForeignKeys)
            {
                writer.Line($"            new StoreForeignKeyInfo(\"{Escape(key.Property)}\", typeof({key.Principal}), StoreDelete.{key.OnDelete}),");
            }

            writer.Line("        ],")
                .Line("        [");
            foreach (var check in table.Checks)
            {
                writer.Line($"            new StoreCheckInfo(\"{Escape(check.Name)}\", \"{Escape(check.Sql)}\"),");
            }

            writer.Line("        ]),");
        }

        writer.Line("];")
            .Close();
        return writer.ToSourceText();
    }

    internal static void EmitInfoRecords(SourceProductionContext output)
    {
        Add(output, "StoreTableInfo", "internal sealed record StoreTableInfo(Type Entity, string Name, IReadOnlyList<string> Key, IReadOnlyList<StoreColumnInfo> Columns, IReadOnlyList<StoreIndexInfo> Indexes, IReadOnlyList<StoreForeignKeyInfo> ForeignKeys, IReadOnlyList<StoreCheckInfo> Checks);");
        Add(output, "StoreColumnInfo", "internal sealed record StoreColumnInfo(string Property, string Column, bool IsNullable, bool IsAutoIncrement, string? DefaultSql);");
        Add(output, "StoreIndexInfo", "internal sealed record StoreIndexInfo(string Name, IReadOnlyList<string> Properties, bool IsUnique, string? Filter);");
        Add(output, "StoreCheckInfo", "internal sealed record StoreCheckInfo(string Name, string Sql);");
        Add(output, "StoreForeignKeyInfo", "internal sealed record StoreForeignKeyInfo(string Property, Type Principal, StoreDelete OnDelete);");
    }

    private static void Add(SourceProductionContext output, string name, string declaration)
    {
        var writer = new SourceWriter().Header()
            .Line("using System;")
            .Line("using System.Collections.Generic;")
            .Line("using Laneforge.Generators;")
            .Line()
            .Line("namespace Laneforge.Persistence;")
            .Line()
            .Line(GeneratedHeader.Attribute)
            .Line(declaration);
        output.AddSource($"Laneforge.Persistence.{name}.g.cs", writer.ToSourceText());
    }

    private static string Bool(bool value) => value ? "true" : "false";

    private static string? Literal(string? value) => value is null ? "null" : $"\"{Escape(value)}\"";

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
