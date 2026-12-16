namespace Laneforge.Cli.Errors;

internal abstract class CliException(LaneforgeErrorKind kind, string title, string errorCode, string message)
    : LaneforgeException(kind, title, errorCode, message);
