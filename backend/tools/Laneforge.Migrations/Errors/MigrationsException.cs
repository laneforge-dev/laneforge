namespace Laneforge.Migrations.Errors;

internal abstract class MigrationsException(LaneforgeErrorKind kind, string title, string errorCode, string message)
    : LaneforgeException(kind, title, errorCode, message);
