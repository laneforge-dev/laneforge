using Laneforge.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Laneforge.Migrations;

internal static class StoreModelBuilder
{
    internal static void Apply(ModelBuilder modelBuilder, IReadOnlyList<StoreTableInfo> tables)
    {
        foreach (var table in tables)
        {
            var entity = modelBuilder.Entity(table.Entity);
            entity.ToTable(table.Name, tableBuilder =>
            {
                foreach (var check in table.Checks)
                {
                    tableBuilder.HasCheckConstraint(check.Name, check.Sql);
                }
            });
            entity.HasKey([.. table.Key]);
            var mapped = table.Columns.Select(static column => column.Property).ToHashSet(StringComparer.Ordinal);
            foreach (var property in table.Entity.GetProperties().Where(static property => property.GetMethod?.IsPublic == true))
            {
                if (!mapped.Contains(property.Name))
                {
                    entity.Ignore(property.Name);
                }
            }

            foreach (var column in table.Columns)
            {
                var property = entity.Property(column.Property)
                    .HasColumnName(column.Column)
                    .IsRequired(!column.IsNullable);
                if (column.IsAutoIncrement)
                {
                    property.ValueGeneratedOnAdd();
                }
                else if (table.Key.Contains(column.Property))
                {
                    property.ValueGeneratedNever();
                }

                if (column.DefaultSql is { } sql)
                {
                    property.HasDefaultValueSql(sql);
                }

                var clrType = Nullable.GetUnderlyingType(property.Metadata.ClrType) ?? property.Metadata.ClrType;
                if (clrType.IsEnum)
                {
                    property.HasConversion(typeof(string));
                }
                else if (IsTextValue(clrType))
                {
                    property.HasConversion((ValueConverter)Activator.CreateInstance(
                        typeof(TextValueConverter<>).MakeGenericType(clrType))!);
                }
            }

            foreach (var index in table.Indexes)
            {
                var built = entity.HasIndex([.. index.Properties], index.Name).IsUnique(index.IsUnique);
                if (index.Filter is { } filter)
                {
                    built.HasFilter(filter);
                }
            }

            foreach (var key in table.ForeignKeys)
            {
                entity.HasOne(key.Principal)
                    .WithMany()
                    .HasForeignKey(key.Property)
                    .OnDelete(ToEf(key.OnDelete));
            }

            var declaredIndexes = table.Indexes
                .Select(index => string.Join("\0", index.Properties))
                .ToHashSet(StringComparer.Ordinal);
            foreach (var index in entity.Metadata.GetIndexes().ToArray())
            {
                var properties = string.Join("\0", index.Properties.Select(static property => property.Name));
                if (!declaredIndexes.Contains(properties))
                {
                    entity.Metadata.RemoveIndex(index);
                }
            }
        }
    }

    private static bool IsTextValue(Type type) =>
        type.GetCustomAttributes(inherit: false).Any(static attribute =>
            attribute.GetType().FullName == "Laneforge.Generators.TextValueAttribute");

    private static DeleteBehavior ToEf(object value) => Convert.ToInt32(value) switch
    {
        0 => DeleteBehavior.Restrict,
        1 => DeleteBehavior.Cascade,
        2 => DeleteBehavior.SetNull,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
    };
}
