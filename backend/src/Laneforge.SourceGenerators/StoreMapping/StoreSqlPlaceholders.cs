using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

internal static class StoreSqlPlaceholders
{
    internal static string Resolve(
        string sql,
        ImmutableArray<StoreColumnModel> columns,
        IReadOnlyDictionary<string, INamedTypeSymbol> enums,
        string table,
        string owner,
        SourceLocation location,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        var builder = new StringBuilder(sql.Length);
        var position = 0;
        while (position < sql.Length)
        {
            var open = sql.IndexOf('{', position);
            if (open < 0)
            {
                builder.Append(sql, position, sql.Length - position);
                break;
            }

            var close = sql.IndexOf('}', open + 1);
            if (close < 0)
            {
                builder.Append(sql, position, sql.Length - position);
                break;
            }

            builder.Append(sql, position, open - position);
            var name = sql.Substring(open + 1, close - open - 1);
            var value = ResolveName(name, columns, enums);
            if (value is null)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.StoreSqlUnknownPlaceholder,
                    location,
                    name,
                    owner,
                    table));
                builder.Append('{').Append(name).Append('}');
            }
            else
            {
                builder.Append(value);
            }

            position = close + 1;
        }

        return builder.ToString();
    }

    private static string? ResolveName(
        string name,
        ImmutableArray<StoreColumnModel> columns,
        IReadOnlyDictionary<string, INamedTypeSymbol> enums)
    {
        var dot = name.IndexOf('.');
        if (dot < 0)
        {
            return columns.FirstOrDefault(column => column.Property == name) is { Column.Length: > 0 } column
                ? column.Column
                : null;
        }

        if (!enums.TryGetValue(name.Substring(0, dot), out var enumType))
        {
            return null;
        }

        var memberName = name.Substring(dot + 1);
        var member = enumType.GetMembers(memberName).OfType<IFieldSymbol>().FirstOrDefault();
        return member?.Find(AttributeNames.Text)?.ConstructorArguments.FirstOrDefault().Value is string text
            ? "'" + text.Replace("'", "''") + "'"
            : null;
    }
}
