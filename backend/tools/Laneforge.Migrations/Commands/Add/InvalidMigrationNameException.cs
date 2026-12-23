namespace Laneforge.Migrations.Commands.Add;

internal sealed class InvalidMigrationNameException(string name)
    : MigrationsException(
        LaneforgeErrorKind.Invalid,
        "Invalid migration name",
        MigrationsErrorCodes.InvalidName,
        "Migration name must match [A-Z][A-Za-z0-9]{2,63}.")
{
    public string Name { get; } = name;

    public override IReadOnlyDictionary<string, string> Values => new ErrorValues { { "name", Name } };
}
