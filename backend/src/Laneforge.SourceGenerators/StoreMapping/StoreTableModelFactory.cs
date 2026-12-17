using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

internal static class StoreTableModelFactory
{
    internal static StoreTableResult Create(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var type = (INamedTypeSymbol)context.TargetSymbol;
        var diagnostics = ImmutableArray.CreateBuilder<GeneratorDiagnostic>();
        var columns = ImmutableArray.CreateBuilder<StoreColumnModel>();
        var location = SourceLocation.From(type.Locations.FirstOrDefault() ?? Location.None);
        var table = context.Attributes[0].ConstructorArguments.FirstOrDefault().Value as string ?? string.Empty;

        if (type.TypeKind != TypeKind.Class
            || type.IsGenericType
            || !type.InstanceConstructors.Any(static constructor =>
                constructor.Parameters.Length == 0 && constructor.DeclaredAccessibility == Accessibility.Public))
        {
            diagnostics.Add(new GeneratorDiagnostic(
                GeneratorDiagnosticKind.StoreTableNotPartialSafe,
                location,
                TypeNames.Readable(TypeNames.FullyQualified(type))));
        }

        foreach (var property in type.GetMembers().OfType<IPropertySymbol>()
                     .Where(static property => !property.IsStatic && property.DeclaredAccessibility == Accessibility.Public))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (property.Has(AttributeNames.StoreIgnore))
            {
                continue;
            }

            var value = StoreValueTypeFactory.Create(property.Type);
            if (!StoreValueTypeFactory.IsSupported(property.Type, value))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    property.Type.TypeKind == TypeKind.Enum
                        ? GeneratorDiagnosticKind.StoreEnumWithoutText
                        : GeneratorDiagnosticKind.StorePropertyTypeUnsupported,
                    SourceLocation.From(property.Locations.FirstOrDefault() ?? Location.None),
                    TypeNames.Readable(TypeNames.FullyQualified(property.Type)),
                    type.Name,
                    property.Name));
                continue;
            }

            var key = property.Find(AttributeNames.StoreKey);
            var columnAttribute = property.Find(AttributeNames.StoreColumn);
            var defaultAttribute = property.Find(AttributeNames.StoreDefault);
            columns.Add(new StoreColumnModel(
                property.Name,
                columnAttribute?.ConstructorArguments.FirstOrDefault().Value as string ?? ToSnakeCase(property.Name),
                TypeNames.FullyQualified(property.Type),
                property.NullableAnnotation == NullableAnnotation.Annotated
                || property.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T },
                key is not null,
                GetNamedInt(key, "Order"),
                GetNamedBool(key, "AutoIncrement"),
                defaultAttribute?.ConstructorArguments.FirstOrDefault().Value as string,
                value));
        }

        if (!columns.Any(static column => column.IsKey))
        {
            diagnostics.Add(new GeneratorDiagnostic(
                GeneratorDiagnosticKind.StoreTableWithoutKey,
                location,
                table));
        }

        var indexes = CreateIndexes(type, table, columns, diagnostics);
        var foreignKeys = CreateForeignKeys(type, columns, diagnostics);
        StoreTableModel? model = diagnostics.Count > 0
            ? null
            : new StoreTableModel(
                TypeNames.FullyQualified(type),
                table,
                new EquatableArray<StoreColumnModel>(columns.ToImmutable()),
                new EquatableArray<StoreIndexModel>(indexes),
                new EquatableArray<StoreForeignKeyModel>(foreignKeys),
                new EquatableArray<StoreCheckModel>(CreateChecks(type)));
        return new StoreTableResult(
            model,
            new EquatableArray<GeneratorDiagnostic>(diagnostics.ToImmutable()));
    }

    internal static void ReportCrossTableDiagnostics(
        SourceProductionContext output,
        EquatableArray<StoreTableModel> tables)
    {
        foreach (var group in tables.GroupBy(static table => table.Table, StringComparer.Ordinal)
                     .Where(static group => group.Count() > 1))
        {
            var duplicates = group.ToArray();
            output.ReportDiagnostic(new GeneratorDiagnostic(
                GeneratorDiagnosticKind.StoreTableNameDuplicate,
                default,
                group.Key,
                duplicates[0].FullyQualifiedEntity,
                duplicates[1].FullyQualifiedEntity).ToDiagnostic());
        }
    }

    private static ImmutableArray<StoreIndexModel> CreateIndexes(
        INamedTypeSymbol type,
        string table,
        ImmutableArray<StoreColumnModel>.Builder columns,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        var indexes = ImmutableArray.CreateBuilder<StoreIndexModel>();
        foreach (var attribute in type.GetAttributes().Where(static attribute =>
                     attribute.AttributeClass?.ToDisplayString() == AttributeNames.StoreIndex))
        {
            var properties = attribute.ConstructorArguments.FirstOrDefault().Values
                .Select(static value => value.Value as string ?? string.Empty)
                .ToImmutableArray();
            var unknown = properties.FirstOrDefault(property => columns.All(column => column.Property != property));
            var isUnique = GetNamedBool(attribute, "IsUnique");
            if (unknown is not null)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.StoreIndexUnknownProperty,
                    SourceLocation.From(type.Locations.FirstOrDefault() ?? Location.None),
                    GetNamedString(attribute, "Name") ?? "<generated>",
                    type.Name,
                    unknown));
                continue;
            }

            var name = GetNamedString(attribute, "Name")
                       ?? (isUnique ? "ux_" : "ix_") + table + "_" + string.Join("_", properties.Select(property =>
                           columns.First(column => column.Property == property).Column));

            indexes.Add(new StoreIndexModel(
                name,
                new EquatableArray<string>(properties),
                isUnique,
                GetNamedString(attribute, "Filter")));
        }

        return indexes.ToImmutable();
    }

    private static ImmutableArray<StoreForeignKeyModel> CreateForeignKeys(
        INamedTypeSymbol type,
        ImmutableArray<StoreColumnModel>.Builder columns,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        var keys = ImmutableArray.CreateBuilder<StoreForeignKeyModel>();
        foreach (var attribute in type.GetAttributes().Where(static attribute =>
                     attribute.AttributeClass?.ToDisplayString() == AttributeNames.StoreForeignKey))
        {
            var property = attribute.ConstructorArguments[0].Value as string ?? string.Empty;
            var principal = attribute.ConstructorArguments[1].Value as INamedTypeSymbol;
            if (principal is null || !principal.Has(AttributeNames.StoreTable))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.StoreForeignKeyTargetNotTable,
                    SourceLocation.From(type.Locations.FirstOrDefault() ?? Location.None),
                    type.Name,
                    property,
                    principal is null ? "<unknown>" : TypeNames.Readable(TypeNames.FullyQualified(principal))));
                continue;
            }

            if (columns.All(column => column.Property != property))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.StoreIndexUnknownProperty,
                    SourceLocation.From(type.Locations.FirstOrDefault() ?? Location.None),
                    "foreign-key",
                    type.Name,
                    property));
                continue;
            }

            keys.Add(new StoreForeignKeyModel(
                property,
                TypeNames.FullyQualified(principal),
                (StoreDelete)GetNamedInt(attribute, "OnDelete")));
        }

        return keys.ToImmutable();
    }

    private static ImmutableArray<StoreCheckModel> CreateChecks(INamedTypeSymbol type) =>
        type.GetAttributes()
            .Where(static attribute => attribute.AttributeClass?.ToDisplayString() == AttributeNames.StoreCheck)
            .Select(static attribute => new StoreCheckModel(
                attribute.ConstructorArguments[0].Value as string ?? string.Empty,
                attribute.ConstructorArguments[1].Value as string ?? string.Empty))
            .ToImmutableArray();

    private static int GetNamedInt(AttributeData? attribute, string name) =>
        attribute?.NamedArguments.FirstOrDefault(argument => argument.Key == name).Value.Value as int? ?? 0;

    private static bool GetNamedBool(AttributeData? attribute, string name) =>
        attribute?.NamedArguments.FirstOrDefault(argument => argument.Key == name).Value.Value as bool? ?? false;

    private static string? GetNamedString(AttributeData attribute, string name) =>
        attribute.NamedArguments.FirstOrDefault(argument => argument.Key == name).Value.Value as string;

    private static string ToSnakeCase(string value)
    {
        var builder = new StringBuilder(value.Length + 8);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (index > 0 && char.IsUpper(character)
                && (char.IsLower(value[index - 1]) || char.IsDigit(value[index - 1])))
            {
                builder.Append('_');
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }
}
