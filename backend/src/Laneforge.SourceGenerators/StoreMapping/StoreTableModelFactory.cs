using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

internal static class StoreTableModelFactory
{
    private const string ConventionKey = "Id";
    private const string RecordSuffix = "Record";

    internal static StoreTableResult Create(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var type = (INamedTypeSymbol)context.TargetSymbol;
        var diagnostics = ImmutableArray.CreateBuilder<GeneratorDiagnostic>();
        var location = LocationOf(type);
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

        var properties = type.GetMembers().OfType<IPropertySymbol>().ToArray();
        var mapped = new List<IPropertySymbol>();
        foreach (var property in properties.Where(static property =>
                     !property.IsStatic && property.DeclaredAccessibility == Accessibility.Public))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var value = StoreValueTypeFactory.Create(property.Type);
            if (value is null)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    property.Type.TypeKind == TypeKind.Enum
                        ? GeneratorDiagnosticKind.StoreEnumWithoutText
                        : GeneratorDiagnosticKind.StorePropertyTypeUnsupported,
                    LocationOf(property),
                    property.Type.TypeKind == TypeKind.Enum ? TypeNames.Readable(TypeNames.FullyQualified(property.Type)) : type.Name,
                    property.Type.TypeKind == TypeKind.Enum ? type.Name : property.Name,
                    property.Type.TypeKind == TypeKind.Enum ? property.Name : TypeNames.Readable(TypeNames.FullyQualified(property.Type))));
                continue;
            }

            mapped.Add(property);
        }

        var keyProperties = KeyProperties(mapped);
        ValidateKeyOrder(table, keyProperties, diagnostics);
        var columns = mapped.Select(property => CreateColumn(property, keyProperties)).ToImmutableArray();
        if (keyProperties.Count == 0)
        {
            diagnostics.Add(new GeneratorDiagnostic(
                GeneratorDiagnosticKind.StoreTableWithoutKey,
                location,
                table));
        }

        var enums = EnumTexts(mapped);
        var indexes = CreateIndexes(type.Name, table, properties, columns, enums, diagnostics);
        var foreignKeys = CreateForeignKeys(type.Name, properties, columns, diagnostics);
        var checks = CreateChecks(type, table, columns, enums, diagnostics);
        var keyColumns = columns.Where(static column => column.IsKey).OrderBy(static column => column.KeyOrder).ToImmutableArray();
        ValidateIndexes(table, indexes, keyColumns, diagnostics);
        ValidateForeignKeyIndexes(type.Name, foreignKeys, indexes, keyColumns, columns, diagnostics);

        StoreTableModel? model = diagnostics.Any(static diagnostic =>
            GeneratorDiagnostics.GetDescriptor(diagnostic.Kind).DefaultSeverity == DiagnosticSeverity.Error)
            ? null
            : new StoreTableModel(
                TypeNames.FullyQualified(type),
                type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString(),
                type.Name.EndsWith(RecordSuffix, StringComparison.Ordinal) && type.Name.Length > RecordSuffix.Length
                    ? type.Name.Substring(0, type.Name.Length - RecordSuffix.Length)
                    : type.Name,
                type.DeclaredAccessibility == Accessibility.Public,
                table,
                keyColumns.Length == 1 ? Underlying(keyColumns[0].FullyQualifiedType) : null,
                new EquatableArray<StoreColumnModel>(columns),
                new EquatableArray<StoreIndexModel>(indexes),
                new EquatableArray<StoreForeignKeyModel>(foreignKeys),
                new EquatableArray<StoreCheckModel>(checks));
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

        var indexOwners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var table in tables)
        {
            foreach (var index in table.Indexes)
            {
                if (indexOwners.TryGetValue(index.Name, out var owner))
                {
                    output.ReportDiagnostic(new GeneratorDiagnostic(
                        GeneratorDiagnosticKind.StoreIndexNameDuplicate,
                        index.Location,
                        index.Name,
                        owner,
                        table.Table).ToDiagnostic());
                    continue;
                }

                indexOwners.Add(index.Name, table.Table);
            }
        }

        var keyTypes = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var table in tables)
        {
            keyTypes[table.FullyQualifiedEntity] = table.KeyType;
        }

        foreach (var table in tables)
        {
            foreach (var key in table.ForeignKeys)
            {
                if (!keyTypes.TryGetValue(key.Principal, out var principalKey) || principalKey == key.ColumnType)
                {
                    continue;
                }

                output.ReportDiagnostic(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.StoreForeignKeyTypeMismatch,
                    key.Location,
                    key.Property,
                    TypeNames.Readable(key.ColumnType),
                    TypeNames.Readable(key.Principal),
                    principalKey is null ? "a composite key" : TypeNames.Readable(principalKey)).ToDiagnostic());
            }
        }
    }

    private static List<IPropertySymbol> KeyProperties(List<IPropertySymbol> mapped)
    {
        var explicitKeys = mapped.Where(static property => property.Has(AttributeNames.StoreKey)).ToList();
        if (explicitKeys.Count > 0)
        {
            return explicitKeys;
        }

        return mapped.Where(static property => property.Name == ConventionKey).ToList();
    }

    private static void ValidateKeyOrder(
        string table,
        List<IPropertySymbol> keys,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        if (keys.Count < 2)
        {
            return;
        }

        var seen = new HashSet<int>();
        foreach (var key in keys)
        {
            var order = GetNamedInt(key.Find(AttributeNames.StoreKey), "Order");
            if (order < 0 || order >= keys.Count || !seen.Add(order))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.StoreKeyOrderInvalid,
                    LocationOf(key),
                    table,
                    key.Name,
                    order.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    (keys.Count - 1).ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }
        }
    }

    private static StoreColumnModel CreateColumn(IPropertySymbol property, List<IPropertySymbol> keys)
    {
        var isKey = keys.Contains(property, SymbolEqualityComparer.Default);
        var underlying = UnderlyingType(property.Type);
        return new StoreColumnModel(
            property.Name,
            ToSnakeCase(property.Name),
            TypeNames.FullyQualified(property.Type),
            SqlType(underlying),
            property.NullableAnnotation == NullableAnnotation.Annotated
            || property.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T },
            isKey,
            isKey ? GetNamedInt(property.Find(AttributeNames.StoreKey), "Order") : 0,
            isKey && keys.Count == 1 && underlying.SpecialType == SpecialType.System_Int64,
            StoreValueTypeFactory.Create(property.Type));
    }

    private static Dictionary<string, INamedTypeSymbol> EnumTexts(List<IPropertySymbol> mapped)
    {
        var enums = new Dictionary<string, INamedTypeSymbol>(StringComparer.Ordinal);
        foreach (var property in mapped)
        {
            if (UnderlyingType(property.Type) is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
            {
                enums[enumType.Name] = enumType;
            }
        }

        return enums;
    }

    private static ImmutableArray<StoreIndexModel> CreateIndexes(
        string entity,
        string table,
        IPropertySymbol[] properties,
        ImmutableArray<StoreColumnModel> columns,
        Dictionary<string, INamedTypeSymbol> enums,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        var indexes = ImmutableArray.CreateBuilder<StoreIndexModel>();
        foreach (var property in properties)
        {
            foreach (var attribute in property.GetAttributes().Where(static attribute =>
                         attribute.AttributeClass?.ToDisplayString() == AttributeNames.StoreIndex))
            {
                var location = LocationOf(property);
                var with = attribute.NamedArguments.FirstOrDefault(static argument => argument.Key == "With").Value;
                var names = new[] { property.Name }
                    .Concat(with.Kind == TypedConstantKind.Array
                        ? with.Values.Select(static value => value.Value as string ?? string.Empty)
                        : [])
                    .ToImmutableArray();
                var unknown = names.FirstOrDefault(name => columns.All(column => column.Property != name));
                if (unknown is not null)
                {
                    diagnostics.Add(new GeneratorDiagnostic(
                        GeneratorDiagnosticKind.StoreIndexUnknownProperty,
                        location,
                        GetNamedString(attribute, "Name") ?? "<generated>",
                        entity,
                        unknown));
                    continue;
                }

                var isUnique = GetNamedBool(attribute, "IsUnique");
                var name = GetNamedString(attribute, "Name")
                           ?? (isUnique ? "ux_" : "ix_") + table + "_" + string.Join("_", names.Select(column =>
                               columns.First(candidate => candidate.Property == column).Column));
                var filter = GetNamedString(attribute, "Filter") is { } sql
                    ? StoreSqlPlaceholders.Resolve(sql, columns, enums, table, name, location, diagnostics)
                    : null;
                indexes.Add(new StoreIndexModel(
                    name,
                    new EquatableArray<string>(names),
                    isUnique,
                    filter,
                    location));
            }
        }

        return indexes.ToImmutable();
    }

    private static ImmutableArray<StoreForeignKeyModel> CreateForeignKeys(
        string entity,
        IPropertySymbol[] properties,
        ImmutableArray<StoreColumnModel> columns,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        var keys = ImmutableArray.CreateBuilder<StoreForeignKeyModel>();
        foreach (var property in properties)
        {
            var attribute = property.Find(AttributeNames.StoreForeignKey);
            if (attribute is null)
            {
                continue;
            }

            var location = LocationOf(property);
            var principal = attribute.ConstructorArguments.FirstOrDefault().Value as INamedTypeSymbol;
            if (principal is null || !principal.Has(AttributeNames.StoreTable))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.StoreForeignKeyTargetNotTable,
                    location,
                    entity,
                    property.Name,
                    principal is null ? "<unknown>" : TypeNames.Readable(TypeNames.FullyQualified(principal))));
                continue;
            }

            if (columns.All(column => column.Property != property.Name))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.StoreForeignKeyNotColumn,
                    location,
                    entity,
                    property.Name));
                continue;
            }

            keys.Add(new StoreForeignKeyModel(
                property.Name,
                TypeNames.FullyQualified(principal),
                (StoreDelete)GetNamedInt(attribute, "OnDelete"),
                TypeNames.FullyQualified(UnderlyingType(property.Type)),
                location));
        }

        return keys.ToImmutable();
    }

    private static ImmutableArray<StoreCheckModel> CreateChecks(
        INamedTypeSymbol type,
        string table,
        ImmutableArray<StoreColumnModel> columns,
        Dictionary<string, INamedTypeSymbol> enums,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        var checks = ImmutableArray.CreateBuilder<StoreCheckModel>();
        foreach (var attribute in type.GetAttributes().Where(static attribute =>
                     attribute.AttributeClass?.ToDisplayString() == AttributeNames.StoreCheck))
        {
            var name = attribute.ConstructorArguments[0].Value as string ?? string.Empty;
            var sql = attribute.ConstructorArguments[1].Value as string ?? string.Empty;
            checks.Add(new StoreCheckModel(
                name,
                StoreSqlPlaceholders.Resolve(sql, columns, enums, table, name, LocationOf(type), diagnostics)));
        }

        return checks.ToImmutable();
    }

    private static void ValidateIndexes(
        string table,
        ImmutableArray<StoreIndexModel> indexes,
        ImmutableArray<StoreColumnModel> keyColumns,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        var primaryKey = keyColumns.Select(static column => column.Property).ToImmutableArray();
        for (var index = 0; index < indexes.Length; index++)
        {
            var candidate = indexes[index];
            if (Covers(candidate, primaryKey, true, null, isEarlier: true))
            {
                Report(candidate, "the primary key");
                continue;
            }

            for (var other = 0; other < indexes.Length; other++)
            {
                if (other != index
                    && Covers(candidate, indexes[other].Properties.ToImmutableArray(), indexes[other].IsUnique, indexes[other].Filter, other < index))
                {
                    Report(candidate, indexes[other].Name);
                    break;
                }
            }
        }

        void Report(StoreIndexModel candidate, string coveredBy) =>
            diagnostics.Add(new GeneratorDiagnostic(
                GeneratorDiagnosticKind.StoreIndexRedundant,
                candidate.Location,
                candidate.Name,
                table,
                coveredBy));
    }

    private static bool Covers(
        StoreIndexModel candidate,
        ImmutableArray<string> columns,
        bool isUnique,
        string? filter,
        bool isEarlier)
    {
        var candidateColumns = candidate.Properties.ToImmutableArray();
        if (columns.IsEmpty || candidateColumns.Length > columns.Length)
        {
            return false;
        }

        for (var position = 0; position < candidateColumns.Length; position++)
        {
            if (candidateColumns[position] != columns[position])
            {
                return false;
            }
        }

        if (filter is not null && filter != candidate.Filter)
        {
            return false;
        }

        var sameColumns = candidateColumns.Length == columns.Length;
        if (candidate.IsUnique && !(sameColumns && isUnique))
        {
            return false;
        }

        var equivalent = sameColumns && candidate.IsUnique == isUnique && candidate.Filter == filter;
        return !equivalent || isEarlier;
    }

    private static void ValidateForeignKeyIndexes(
        string entity,
        ImmutableArray<StoreForeignKeyModel> foreignKeys,
        ImmutableArray<StoreIndexModel> indexes,
        ImmutableArray<StoreColumnModel> keyColumns,
        ImmutableArray<StoreColumnModel> columns,
        ImmutableArray<GeneratorDiagnostic>.Builder diagnostics)
    {
        foreach (var key in foreignKeys)
        {
            var leadsKey = keyColumns.Length > 0 && keyColumns[0].Property == key.Property;
            var leadsIndex = indexes.Any(index => index.Filter is null && index.Properties.First() == key.Property);
            if (leadsKey || leadsIndex)
            {
                continue;
            }

            diagnostics.Add(new GeneratorDiagnostic(
                GeneratorDiagnosticKind.StoreForeignKeyNotIndexed,
                key.Location,
                entity,
                key.Property,
                columns.First(column => column.Property == key.Property).Column));
        }
    }

    private static ITypeSymbol UnderlyingType(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;

    private static string Underlying(string fullyQualifiedType) =>
        fullyQualifiedType.EndsWith("?", StringComparison.Ordinal)
            ? fullyQualifiedType.Substring(0, fullyQualifiedType.Length - 1)
            : fullyQualifiedType;

    private static string SqlType(ITypeSymbol type) => type.SpecialType switch
    {
        SpecialType.System_Boolean or SpecialType.System_Int32 or SpecialType.System_Int64 => "INTEGER",
        SpecialType.System_Double => "REAL",
        _ when type is IArrayTypeSymbol => "BLOB",
        _ => "TEXT"
    };

    private static SourceLocation LocationOf(ISymbol symbol) =>
        SourceLocation.From(symbol.Locations.FirstOrDefault() ?? Location.None);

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
