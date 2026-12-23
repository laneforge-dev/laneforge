namespace Laneforge.Migrations.Commands.Add;

internal sealed class MigrationNotCreatedException(string message)
    : MigrationsException(
        LaneforgeErrorKind.Failed,
        "Migration not created",
        MigrationsErrorCodes.MigrationNotCreated,
        message);
