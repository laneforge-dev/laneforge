using Laneforge.SourceGenerators.Generators.Options.Enums;
using Laneforge.SourceGenerators.Generators.Options.Models;

namespace Laneforge.SourceGenerators.Generators.Options;

internal static class OptionRenderer
{
    private const string ConfigurationSection = "global::Microsoft.Extensions.Configuration.IConfigurationSection";
    private const string ConfigurationPath = "global::Microsoft.Extensions.Configuration.ConfigurationPath";
    private const string Culture = "global::System.Globalization.CultureInfo.InvariantCulture";

    internal static void RenderRegistrations(
        StringBuilder registrations,
        IEnumerable<OptionRegistration> options,
        CancellationToken cancellationToken)
    {
        foreach (var option in options.OrderBy(static option => option.TypeName, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();

            registrations
                .Append("        services.AddOptions<")
                .Append(option.TypeName)
                .AppendLine(">()")
                .AppendLine("            .Configure<global::Microsoft.Extensions.Configuration.IConfiguration>(")
                .Append("                static (options, configuration) => ")
                .Append(option.MethodName)
                .Append("(options, configuration.GetSection(")
                .Append(SymbolDisplay.FormatLiteral(option.SectionName, true))
                .AppendLine(")))")
                .AppendLine("            .ValidateOnStart();");
        }
    }

    internal static void RenderBindMethods(
        StringBuilder methods,
        IEnumerable<OptionBindingType> types,
        CancellationToken cancellationToken)
    {
        var rendered = false;

        foreach (var type in types
                     .GroupBy(static type => type.MethodName, StringComparer.Ordinal)
                     .Select(static group => group.First())
                     .OrderBy(static type => type.MethodName, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            rendered = true;

            methods
                .AppendLine()
                .Append("    private static void ")
                .Append(type.MethodName)
                .Append('(')
                .Append(type.TypeName)
                .Append(" options, ")
                .Append(ConfigurationSection)
                .AppendLine(" section)")
                .AppendLine("    {");

            foreach (var property in type.Properties)
            {
                RenderProperty(methods, property);
            }

            methods.AppendLine("    }");
        }

        if (!rendered)
        {
            return;
        }

        methods
            .AppendLine()
            .AppendLine("    private static global::System.InvalidOperationException InvalidValue(string path, string value, string typeName) =>")
            .AppendLine("        new global::System.InvalidOperationException(")
            .AppendLine("            \"Failed to convert configuration value '\" + value + \"' at '\" + path + \"' to type '\" + typeName + \"'.\");");
    }

    private static void RenderProperty(StringBuilder methods, OptionProperty property)
    {
        var key = SymbolDisplay.FormatLiteral(property.Name, true);

        switch (property.Kind)
        {
            case OptionPropertyKind.Value:
                methods
                    .AppendLine("        {")
                    .Append("            var value = section[").Append(key).AppendLine("];")
                    .AppendLine("            if (value is not null)")
                    .AppendLine("            {")
                    .Append("                options.").Append(property.Name).Append(" = ")
                    .Append(Parse(property.ValueKind, property.ValueTypeName, "value",
                        ConfigurationPath + ".Combine(section.Path, " + key + ")"))
                    .AppendLine(";")
                    .AppendLine("            }")
                    .AppendLine("        }");
                break;
            case OptionPropertyKind.Collection:
                methods
                    .AppendLine("        {")
                    .Append("            var child = section.GetSection(").Append(key).AppendLine(");")
                    .AppendLine("            if (global::Microsoft.Extensions.Configuration.ConfigurationExtensions.Exists(child))")
                    .AppendLine("            {")
                    .Append("                var items = new global::System.Collections.Generic.List<")
                    .Append(property.ValueTypeName).AppendLine(">();")
                    .AppendLine("                foreach (var item in child.GetChildren())")
                    .AppendLine("                {")
                    .AppendLine("                    var itemValue = item.Value;")
                    .AppendLine("                    if (itemValue is not null)")
                    .AppendLine("                    {")
                    .Append("                        items.Add(")
                    .Append(Parse(property.ValueKind, property.ValueTypeName, "itemValue", "item.Path"))
                    .AppendLine(");")
                    .AppendLine("                    }")
                    .AppendLine("                }")
                    .Append("                options.").Append(property.Name)
                    .AppendLine(property.CollectionKind == OptionCollectionKind.Array ? " = items.ToArray();" : " = items;")
                    .AppendLine("            }")
                    .AppendLine("        }");
                break;
            case OptionPropertyKind.Nested:
                methods
                    .AppendLine("        {")
                    .Append("            var child = section.GetSection(").Append(key).AppendLine(");")
                    .AppendLine("            if (global::Microsoft.Extensions.Configuration.ConfigurationExtensions.Exists(child))")
                    .AppendLine("            {");

                if (property.CanSet)
                {
                    methods
                        .Append("                options.").Append(property.Name).Append(" ??= new ")
                        .Append(property.ValueTypeName).AppendLine("();")
                        .Append("                ").Append(property.NestedMethodName)
                        .Append("(options.").Append(property.Name).AppendLine(", child);");
                }
                else
                {
                    methods
                        .Append("                if (options.").Append(property.Name).AppendLine(" is { } existing)")
                        .AppendLine("                {")
                        .Append("                    ").Append(property.NestedMethodName).AppendLine("(existing, child);")
                        .AppendLine("                }");
                }

                methods
                    .AppendLine("            }")
                    .AppendLine("        }");
                break;
        }
    }

    private static string Parse(OptionValueKind kind, string typeName, string value, string path)
    {
        var failure = " : throw InvalidValue(" + path + ", " + value + ", "
                      + SymbolDisplay.FormatLiteral(TypeNames.Readable(typeName), true) + ")";

        return kind switch
        {
            OptionValueKind.String => value,
            OptionValueKind.Boolean =>
                "global::System.Boolean.TryParse(" + value + ", out var parsed) ? parsed" + failure,
            OptionValueKind.Integer =>
                typeName + ".TryParse(" + value + ", global::System.Globalization.NumberStyles.Integer, "
                + Culture + ", out var parsed) ? parsed" + failure,
            OptionValueKind.Floating =>
                typeName + ".TryParse(" + value + ", global::System.Globalization.NumberStyles.Float | "
                + "global::System.Globalization.NumberStyles.AllowThousands, " + Culture
                + ", out var parsed) ? parsed" + failure,
            OptionValueKind.Decimal =>
                typeName + ".TryParse(" + value + ", global::System.Globalization.NumberStyles.Number, "
                + Culture + ", out var parsed) ? parsed" + failure,
            OptionValueKind.Guid =>
                "global::System.Guid.TryParse(" + value + ", out var parsed) ? parsed" + failure,
            OptionValueKind.TimeSpan =>
                "global::System.TimeSpan.TryParse(" + value + ", " + Culture + ", out var parsed) ? parsed" + failure,
            OptionValueKind.Uri =>
                "global::System.Uri.TryCreate(" + value
                + ", global::System.UriKind.RelativeOrAbsolute, out var parsed) ? parsed" + failure,
            OptionValueKind.Enum =>
                "global::System.Enum.TryParse<" + typeName + ">(" + value + ", true, out var parsed) ? parsed" + failure,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
