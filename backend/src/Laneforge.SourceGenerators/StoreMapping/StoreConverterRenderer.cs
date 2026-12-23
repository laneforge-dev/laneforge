using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

internal static class StoreConverterRenderer
{
    internal const string TimestampType = "global::System.DateTimeOffset";
    internal const string TimestampConverter = "UtcTimestampStoreConverter";

    internal static bool HasTimestamps(EquatableArray<StoreTableModel> tables) =>
        tables.SelectMany(static table => table.Columns)
            .Any(static column => column.Value is { FullyQualifiedType: TimestampType });

    internal static void Emit(SourceProductionContext output, EquatableArray<StoreTableModel> tables)
    {
        if (HasTimestamps(tables))
        {
            EmitTimestampConverter(output);
        }

        var values = tables.SelectMany(static table => table.Columns)
            .Where(static column => column.Value is { Kind: not StoreValueKind.Plain })
            .Select(static column => column.Value!.Value)
            .GroupBy(static value => value.FullyQualifiedType, StringComparer.Ordinal)
            .Select(static group => group.First());
        foreach (var value in values)
        {
            var writer = new SourceWriter().Header()
                .Line("namespace Laneforge.Persistence;")
                .Line()
                .Line(GeneratedHeader.Attribute)
                .Open($"internal sealed class {value.ConverterName} : global::SQLite.Framework.ISQLiteTypeConverter")
                .Line("public global::SQLite.Framework.Enums.SQLiteColumnType ColumnType => global::SQLite.Framework.Enums.SQLiteColumnType.Text;")
                .Line();
            if (value.Kind == StoreValueKind.EnumText)
            {
                writer.Line($"public object? ToDatabase(object? value) => value is {value.FullyQualifiedType} typed ? {value.TextClass}.ToText(typed) : null;")
                    .Line($"public object? FromDatabase(object? value) => value is string text ? {value.TextClass}.Parse(text) : null;");
            }
            else
            {
                writer.Line($"public object? ToDatabase(object? value) => value is {value.FullyQualifiedType} typed ? typed.Value : null;")
                    .Line($"public object? FromDatabase(object? value) => value is string text ? new {value.FullyQualifiedType}(text) : null;");
            }

            writer.Close();
            output.AddSource($"Laneforge.Persistence.{value.ConverterName}.g.cs", writer.ToSourceText());
        }
    }

    private static void EmitTimestampConverter(SourceProductionContext output)
    {
        var writer = new SourceWriter().Header()
            .Line("namespace Laneforge.Persistence;")
            .Line()
            .Line(GeneratedHeader.Attribute)
            .Open($"internal sealed class {TimestampConverter} : global::SQLite.Framework.ISQLiteTypeConverter")
            .Line("public global::SQLite.Framework.Enums.SQLiteColumnType ColumnType => global::SQLite.Framework.Enums.SQLiteColumnType.Text;")
            .Line()
            .Line($"public object? ToDatabase(object? value) => value is {TimestampType} typed ? typed.ToUniversalTime().ToString(\"O\", global::System.Globalization.CultureInfo.InvariantCulture) : null;")
            .Line($"public object? FromDatabase(object? value) => value is string text ? {TimestampType}.Parse(text, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.RoundtripKind).ToUniversalTime() : null;")
            .Close();
        output.AddSource($"Laneforge.Persistence.{TimestampConverter}.g.cs", writer.ToSourceText());
    }
}
