namespace Laneforge.Migrations.Commands.Add;

internal readonly record struct MigrationName(string Value)
{
    internal static MigrationName Parse(string value)
    {
        if (value.Length is < 3 or > 64
            || value[0] is not (>= 'A' and <= 'Z')
            || value.Skip(1).Any(static character => !char.IsAsciiLetterOrDigit(character)))
        {
            throw new InvalidMigrationNameException(value);
        }

        return new MigrationName(value);
    }

    public override string ToString() => Value;
}
